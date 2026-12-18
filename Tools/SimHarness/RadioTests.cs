using System.Linq;
using System;
using RiseToGlory.Core;

/// <summary>Radio file handling that doesn't need the engine: which files need a safe copy, and display titles.</summary>
static class RadioTests
{
    static int failures;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        failures++;
        Console.WriteLine("FAIL: " + what);
    }

    public static int Run()
    {
        failures = 0;
        // Unity's file loader 404s on names that need URL escaping: those play from a safely named copy.
        Check(RadioFiles.NeedsSafeCopy("Phantom Liberty ｜ Cyberpunk 2077： Phantom Liberty.wav"), "full-width characters need a safe copy");
        Check(RadioFiles.NeedsSafeCopy("Song #1.mp3"), "# needs a safe copy");
        Check(RadioFiles.NeedsSafeCopy("100% Hits.ogg"), "% needs a safe copy");
        Check(RadioFiles.NeedsSafeCopy("Joy Crookes - Feet Don't Fail Me Now.wav"), "apostrophe needs a safe copy");
        Check(!RadioFiles.NeedsSafeCopy("Blur - Song 2.wav"), "plain names load directly");
        var safe = RadioFiles.SafeName(@"C:\Radio\Phantom ｜ Liberty.wav", 123456, 638700000000000000);
        Check(safe.EndsWith(".wav") && !RadioFiles.NeedsSafeCopy(safe), "safe copy name is plain and keeps the extension: " + safe);
        Check(safe != RadioFiles.SafeName(@"C:\Radio\Phantom ｜ Liberty.wav", 999, 638700000000000000), "safe name changes when the file changes");

        Check(RadioFiles.IsSong("a.WAV") && RadioFiles.IsSong("b.mp3") && RadioFiles.IsSong("c.ogg") && !RadioFiles.IsSong("README.txt"), "song extensions");

        Check(RadioFiles.Title("Blur - Song 2 (Official Music Video) - Blur.wav") == "Blur - Song 2", "title: " + RadioFiles.Title("Blur - Song 2 (Official Music Video) - Blur.wav"));
        Check(RadioFiles.Title("MGMT - Kids (Lyrics) - 7clouds.wav") == "MGMT - Kids", "title: " + RadioFiles.Title("MGMT - Kids (Lyrics) - 7clouds.wav"));
        Check(RadioFiles.Title("Smallpools - Dreaming (Official Audio) - smallpoolsVEVO.wav") == "Smallpools - Dreaming", "title: " + RadioFiles.Title("Smallpools - Dreaming (Official Audio) - smallpoolsVEVO.wav"));
        Check(RadioFiles.Title("Artist - Song.mp3") == "Artist - Song", "plain title kept");
        Check(RadioFiles.Title("my_cool_track.ogg") == "my cool track", "underscores become spaces");
        Check(RadioFiles.Title("Phantom Liberty ｜ Cyberpunk 2077： Score.wav") == "Phantom Liberty | Cyberpunk 2077: Score", "full-width characters shown as normal ones: " + RadioFiles.Title("Phantom Liberty ｜ Cyberpunk 2077： Score.wav"));

        // Songs packaged with the game and the same songs in your own Radio folder play once.
        var unique = RadioFiles.Unique(new[]
        {
            @"Game\StreamingAssets\Radio\Blur - Song 2.ogg",
            @"Game\StreamingAssets\Radio\Joy Crookes - Feet Dont Fail Me Now.ogg",
            @"Saves\Radio\Blur - Song 2 (Official Music Video) - Blur.wav",
            @"Saves\Radio\Joy Crookes - Feet Don't Fail Me Now (Official Video) - JoyCrookesVEVO.wav",
            @"Saves\Radio\My Own Song.mp3",
        }).ToList();
        Check(unique.Count == 3, $"duplicates by title are dropped: {unique.Count} left");
        Check(unique[0].StartsWith("Game") && unique[1].StartsWith("Game") && unique[2].EndsWith("My Own Song.mp3"), "the first copy of each song is kept, in order");

        Console.WriteLine(failures == 0 ? "RadioTests: all passed" : $"RadioTests: {failures} failure(s)");
        return failures == 0 ? 0 : 1;
    }
}
