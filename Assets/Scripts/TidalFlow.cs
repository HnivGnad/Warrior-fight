using UnityEngine;

// Shared by the Regent's breaker and the wave following Undertow Anchor.
public static class TidalFlow
{
    private static readonly Sprite[] Frames = new Sprite[8];

    // The lowest three rows contain scattered foam below the waterline.
    public static float BaseInset(Sprite sprite) => 3f / sprite.pixelsPerUnit;

    public static Sprite Frame(float age, float timeLeft)
    {
        // Rise once, keep the crest rolling, then break into foam.
        int step = Mathf.FloorToInt(age * 12);
        int index = step < 3 ? step : 5 - Mathf.Abs((step - 2) % 6 - 3);
        if (timeLeft < .16f)
            index = Mathf.Clamp(7 - Mathf.FloorToInt(timeLeft * 18), 5, 7);

        if (!Frames[index])
            Frames[index] = Resources.Load<Sprite>("TidalFlow/Surge" + index);
        return Frames[index];
    }
}
