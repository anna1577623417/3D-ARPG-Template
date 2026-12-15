using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Arpg.Tests
{
    public class ResourceGovernanceTests
    {
        [Test]
        public void ProductionContentHasNoExperimentalDependencies()
        {
            var violations = AssetDatabase.GetAllAssetPaths()
                .Where(IsProductionContent)
                .Where(path => !AssetDatabase.IsValidFolder(path))
                .SelectMany(path => ExperimentalDependencies(path)
                    .Select(dependency => $"{path} -> {dependency}"))
                .ToArray();

            Assert.That(violations, Is.Empty, "CONTENT_EXPERIMENT_DEPENDENCY");
        }

        [Test]
        public void DetectsRealPrefabReferenceToExperimentalMaterial()
        {
            var parent = "Assets";
            var folder = AssetDatabase.CreateFolder(parent, "GovernanceFixture" + System.Guid.NewGuid().ToString("N"));
            var root = AssetDatabase.GUIDToAssetPath(folder);
            Assert.That(root, Is.Not.Empty);
            var instance = new GameObject("Fixture");
            try
            {
                AssetDatabase.CreateFolder(root, "Sandbox");
                var materialPath = root + "/Sandbox/MAT_Fixture.mat";
                var shader = Shader.Find("Hidden/InternalErrorShader");
                Assert.That(shader, Is.Not.Null);
                var material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
                instance.AddComponent<MeshRenderer>().sharedMaterial = material;
                var prefabPath = root + "/PF_Fixture.prefab";
                Assert.That(PrefabUtility.SaveAsPrefabAsset(instance, prefabPath), Is.Not.Null);
                Assert.That(ExperimentalDependencies(prefabPath), Does.Contain(materialPath));
            }
            finally
            {
                Object.DestroyImmediate(instance);
                AssetDatabase.DeleteAsset(root);
            }
        }

        private static bool IsProductionContent(string path) =>
            path.StartsWith("Assets/Arpg/Content/", System.StringComparison.Ordinal) ||
            path.StartsWith("Assets/ARPG/Content/", System.StringComparison.Ordinal);

        private static IEnumerable<string> ExperimentalDependencies(string path) =>
            AssetDatabase.GetDependencies(path, true).Where(dependency =>
                dependency != path && dependency.StartsWith("Assets/", System.StringComparison.Ordinal) &&
                dependency.Split('/').Any(segment => segment == "Sandbox" || segment == "TestAssets"));
    }
}
