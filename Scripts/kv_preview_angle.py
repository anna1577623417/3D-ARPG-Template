"""Direction labels for KV preview overlays. Keep Unity sampling angles intact."""


def direction_label(yaw):
    # Unity yaw is clockwise from up. Show (-180, 180] from screen right.
    degrees = (90 - round(float(yaw))) % 360
    if degrees > 180:
        degrees -= 360
    return f"{degrees:+d}°" if degrees else "0°"


if __name__ == "__main__":
    for yaw, expected in zip(range(90, -271, -45),
                             ("0°", "+45°", "+90°", "+135°", "+180°",
                              "-135°", "-90°", "-45°", "0°")):
        for turn in (-360, 0, 360):
            assert direction_label(yaw + turn) == expected
