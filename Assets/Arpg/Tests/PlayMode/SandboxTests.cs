using System.Collections;
using Arpg.Sandbox;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Arpg.Tests
{
    public class SandboxTests
    {
        [UnityTest]
        [Category("Regression")]
        public IEnumerator LoadsRegisteredSceneAndRunsHealthExperiment()
        {
            yield return SceneManager.LoadSceneAsync("Sandbox");
            var experiment = Object.FindFirstObjectByType<HealthExperiment>();
            Assert.That(experiment, Is.Not.Null);
            Assert.That(experiment.Current, Is.EqualTo(100));
            experiment.ApplyDamage();
            Assert.That(experiment.Current, Is.EqualTo(75));
            experiment.ApplyHealing();
            Assert.That(experiment.Current, Is.EqualTo(100));
        }
    }
}
