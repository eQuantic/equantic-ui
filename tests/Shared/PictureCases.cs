namespace eQuantic.UI.Tests;

/// <summary>
/// The pictures every platform's loader is held to, so one table says what a picture is on all of them: Core Graphics and
/// WIC read it in the native tests, and Android's in <c>tests/AndroidPictures</c>, on an emulator (#302).
/// <para>
/// A case of two colours holds the left half's and the right half's. The files were made for this table, each from the
/// colours it states.
/// </para>
/// </summary>
public static class PictureCases
{
    /// <summary>What every platform decodes.</summary>
    public static readonly PictureCase[] Everywhere =
    [
        // PNG is straight alpha, and so is the engine's contract.
        new("png-straight-alpha", "image/png",
            "iVBORw0KGgoAAAANSUhEUgAAAAMAAAACCAYAAACddGYaAAAAHklEQVR42mP4z8DwHwwZ/v9n4BKRa/gPpDWMbP4DAJBAC0n2ceDMAAAAAElFTkSuQmCC",
            3, 2, 1, [255, 0, 0, 255,  0, 255, 0, 255,  0, 0, 255, 255,  10, 20, 30, 128,  255, 255, 255, 0,  40, 50, 60, 255]),
        // Sixteen bits a channel come down to eight, with the alpha still straight.
        new("png-sixteen-bits", "image/png",
            "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABEAYAAACksqPJAAAAGUlEQVR42mMQEGho+PDh//8TJ4yMuLgaGgBHoggHz6ReCwAAAABJRU5ErkJggg==",
            2, 1, 1, [16, 128, 240, 255,  200, 50, 10, 128]),
        // One channel of grey, and its alpha.
        new("png-grey-with-alpha", "image/png",
            "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAQAAABeK7cBAAAADUlEQVR42mM48T+qAQAHVgKirHYNGwAAAABJRU5ErkJggg==",
            2, 1, 1, [200, 200, 200, 255,  90, 90, 90, 128]),
        // Colours of a palette, one of them see-through.
        new("png-palette", "image/png",
            "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAMAAADD/I+4AAAABlBMVEUMIjjStJZL82kNAAAAAnRSTlP/AOW3MEoAAAALSURBVHjaY2BgBAAABAACLN5IrQAAAABJRU5ErkJggg==",
            2, 1, 0, [12, 34, 56, 255,  0, 0, 0, 0]),
        // The first frame.
        new("gif", "image/gif",
            "R0lGODdhIAAQAIEAANweKBRayAAAAAAAACwAAAAAIAAQAEAISAABCBxIsCCAAAgTKlwYwKDDgQwjJnz4UKJEig4tRsRoUCNDjgU9LgRJUKRCkhBNIkQpUOVKli4bwnTJ8iDNmSprxtR5E2XMgAA7",
            32, 16, 0, [220, 30, 40, 255,  20, 90, 200, 255]),
        // A GIF whose second colour is see-through.
        new("gif-see-through", "image/gif",
            "R0lGODlhBAACAIEAANweKBRayAAAAAAAACH5BAEAAAEALAAAAAAEAAIAAAgJAAEACBBAIMGAADs=",
            4, 2, 0, [220, 30, 40, 255,  0, 0, 0, 0]),
        // No alpha in the file, which is opaque.
        new("jpeg", "image/jpeg",
            "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAIBAQEBAQIBAQECAgICAgQDAgICAgUEBAMEBgUGBgYFBgYGBwkIBgcJBwYGCAsICQoKCgoKBggLDAsKDAkKCgr/2wBDAQICAgICAgUDAwUKBwYHCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgr/wAARCAAQACADAREAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUFBAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAECAxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVmZ2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq8vP09fb3+Pn6/9oADAMBAAIRAxEAPwD5fr8TP9eAoAx6/wBeD/nXCgDYr/Ic/wCigKAMev8AXg/51woA/9k=",
            32, 16, 3, [220, 30, 40, 255,  20, 90, 200, 255]),
        // One channel, as a scanned page has.
        new("jpeg-grey", "image/jpeg",
            "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAIBAQEBAQIBAQECAgICAgQDAgICAgUEBAMEBgUGBgYFBgYGBwkIBgcJBwYGCAsICQoKCgoKBggLDAsKDAkKCgr/wAALCAAQACABAREA/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUFBAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi4+Tl5ufo6erx8vP09fb3+Pn6/9oACAEBAAA/AP0gor+c+iv6MKK/nPor/9k=",
            32, 16, 3, [200, 200, 200, 255,  60, 60, 60, 255]),
        // One picture in each of the eight turns a camera states (#3072), every one shown the same way up.
        // Upright.
        Turned("jpeg-turned-1", "image/jpeg", 8, "/9j/4QAiRXhpZgAATU0AKgAAAAgAAQESAAMAAAABAAEAAAAAAAD/4AAQSkZJRgABAQAAAQABAAD/2wBDAAIBAQEBAQIBAQECAgICAgQDAgICAgUEBAMEBgUGBgYFBgYGBwkIBgcJBwYGCAsICQoKCgoKBggLDAsKDAkKCgr/2wBDAQICAgICAgUDAwUKBwYHCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgr/wAARCAAQABgDAREAAhEBAxEB/8QAFwAAAwEAAAAAAAAAAAAAAAAABggJB//EABQQAQAAAAAAAAAAAAAAAAAAAAD/xAAaAQACAgMAAAAAAAAAAAAAAAAJCgAIBQYH/8QAFBEBAAAAAAAAAAAAAAAAAAAAAP/aAAwDAQACEQMRAD8AV9xMXgaMgWfZmLQ3hbQreJ4iOY4Qmapaub//2Q=="),
        // Mirrored.
        Turned("jpeg-turned-2", "image/jpeg", 8, "/9j/4QAiRXhpZgAASUkqAAgAAAABABIBAwABAAAAAgAAAAAAAAD/4AAQSkZJRgABAQAAAQABAAD/2wBDAAIBAQEBAQIBAQECAgICAgQDAgICAgUEBAMEBgUGBgYFBgYGBwkIBgcJBwYGCAsICQoKCgoKBggLDAsKDAkKCgr/2wBDAQICAgICAgUDAwUKBwYHCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgr/wAARCAAQABgDAREAAhEBAxEB/8QAFwABAAMAAAAAAAAAAAAAAAAACAYHCf/EABQQAQAAAAAAAAAAAAAAAAAAAAD/xAAaAQACAgMAAAAAAAAAAAAAAAAICQAKBQYH/8QAFBEBAAAAAAAAAAAAAAAAAAAAAP/aAAwDAQACEQMRAD8AI5hgT1mFLtHQtj1mAF3bChzMFoIxtwrjo//Z"),
        // Upside down.
        Turned("jpeg-turned-3", "image/jpeg", 8, "/9j/4QAiRXhpZgAATU0AKgAAAAgAAQESAAMAAAABAAMAAAAAAAD/4AAQSkZJRgABAQAAAQABAAD/2wBDAAIBAQEBAQIBAQECAgICAgQDAgICAgUEBAMEBgUGBgYFBgYGBwkIBgcJBwYGCAsICQoKCgoKBggLDAsKDAkKCgr/2wBDAQICAgICAgUDAwUKBwYHCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgr/wAARCAAQABgDAREAAhEBAxEB/8QAFwABAAMAAAAAAAAAAAAAAAAACQYHCP/EABQQAQAAAAAAAAAAAAAAAAAAAAD/xAAZAQACAwEAAAAAAAAAAAAAAAAACgUICQb/xAAUEQEAAAAAAAAAAAAAAAAAAAAA/9oADAMBAAIRAxEAPwAdwGzFtFjDcFxwEs0gzDWYyXcOhaPMwP/Z"),
        // Mirrored, upside down.
        Turned("jpeg-turned-4", "image/jpeg", 8, "/9j/4QAiRXhpZgAASUkqAAgAAAABABIBAwABAAAABAAAAAAAAAD/4AAQSkZJRgABAQAAAQABAAD/2wBDAAIBAQEBAQIBAQECAgICAgQDAgICAgUEBAMEBgUGBgYFBgYGBwkIBgcJBwYGCAsICQoKCgoKBggLDAsKDAkKCgr/2wBDAQICAgICAgUDAwUKBwYHCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgr/wAARCAAQABgDAREAAhEBAxEB/8QAFwABAAMAAAAAAAAAAAAAAAAACAYHCf/EABQQAQAAAAAAAAAAAAAAAAAAAAD/xAAaAQACAgMAAAAAAAAAAAAAAAAICQAKBQYH/8QAFBEBAAAAAAAAAAAAAAAAAAAAAP/aAAwDAQACEQMRAD8AfhPYjGI6xwgZhLDmdDiZvCaMgrPqzNobw//Z"),
        // Mirrored, on its side.
        Turned("jpeg-turned-5", "image/jpeg", 8, "/9j/4QAiRXhpZgAATU0AKgAAAAgAAQESAAMAAAABAAUAAAAAAAD/4AAQSkZJRgABAQAAAQABAAD/2wBDAAIBAQEBAQIBAQECAgICAgQDAgICAgUEBAMEBgUGBgYFBgYGBwkIBgcJBwYGCAsICQoKCgoKBggLDAsKDAkKCgr/2wBDAQICAgICAgUDAwUKBwYHCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgr/wAARCAAYABADAREAAhEBAxEB/8QAFwAAAwEAAAAAAAAAAAAAAAAAAwgJB//EABQQAQAAAAAAAAAAAAAAAAAAAAD/xAAWAQEBAQAAAAAAAAAAAAAAAAAJBwj/xAAUEQEAAAAAAAAAAAAAAAAAAAAA/9oADAMBAAIRAxEAPwBX0TLws4OdhNJclAi2XkQLoIrAwyXjzawf/9k="),
        // On its side, as a phone held upright stores it.
        Turned("jpeg-turned-6", "image/jpeg", 8, "/9j/4QAiRXhpZgAASUkqAAgAAAABABIBAwABAAAABgAAAAAAAAD/4AAQSkZJRgABAQAAAQABAAD/2wBDAAIBAQEBAQIBAQECAgICAgQDAgICAgUEBAMEBgUGBgYFBgYGBwkIBgcJBwYGCAsICQoKCgoKBggLDAsKDAkKCgr/2wBDAQICAgICAgUDAwUKBwYHCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgr/wAARCAAYABADAREAAhEBAxEB/8QAFwAAAwEAAAAAAAAAAAAAAAAABQgJB//EABQQAQAAAAAAAAAAAAAAAAAAAAD/xAAWAQEBAQAAAAAAAAAAAAAAAAAJCAf/xAAUEQEAAAAAAAAAAAAAAAAAAAAA/9oADAMBAAIRAxEAPwBRyGJPJePNWCjjI0LsvIgXQcG+uxZwc6E3/9k="),
        // Mirrored, on its other side.
        Turned("jpeg-turned-7", "image/jpeg", 8, "/9j/4QAiRXhpZgAATU0AKgAAAAgAAQESAAMAAAABAAcAAAAAAAD/4AAQSkZJRgABAQAAAQABAAD/2wBDAAIBAQEBAQIBAQECAgICAgQDAgICAgUEBAMEBgUGBgYFBgYGBwkIBgcJBwYGCAsICQoKCgoKBggLDAsKDAkKCgr/2wBDAQICAgICAgUDAwUKBwYHCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgr/wAARCAAYABADAREAAhEBAxEB/8QAFwABAAMAAAAAAAAAAAAAAAAACQMHCP/EABQQAQAAAAAAAAAAAAAAAAAAAAD/xAAXAQEBAQEAAAAAAAAAAAAAAAAJAAgH/8QAFBEBAAAAAAAAAAAAAAAAAAAAAP/aAAwDAQACEQMRAD8AHdJtAhjJ6Nycni0B3iLLQNcugYyMN2P/2Q=="),
        // On its other side.
        Turned("jpeg-turned-8", "image/jpeg", 8, "/9j/4QAiRXhpZgAASUkqAAgAAAABABIBAwABAAAACAAAAAAAAAD/4AAQSkZJRgABAQAAAQABAAD/2wBDAAIBAQEBAQIBAQECAgICAgQDAgICAgUEBAMEBgUGBgYFBgYGBwkIBgcJBwYGCAsICQoKCgoKBggLDAsKDAkKCgr/2wBDAQICAgICAgUDAwUKBwYHCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgr/wAARCAAYABADAREAAhEBAxEB/8QAFwAAAwEAAAAAAAAAAAAAAAAABQgJB//EABQQAQAAAAAAAAAAAAAAAAAAAAD/xAAWAQEBAQAAAAAAAAAAAAAAAAAJCAf/xAAUEQEAAAAAAAAAAAAAAAAAAAAA/9oADAMBAAIRAxEAPwB/A9qMRjIwuwDJAhNqA7xFpxtcXQdAhiT3/9k="),
        // The EXIF after the frame header, which a browser reads all the same.
        Turned("jpeg-turned-late", "image/jpeg", 8, "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAIBAQEBAQIBAQECAgICAgQDAgICAgUEBAMEBgUGBgYFBgYGBwkIBgcJBwYGCAsICQoKCgoKBggLDAsKDAkKCgr/2wBDAQICAgICAgUDAwUKBwYHCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgr/wAARCAAYABADAREAAhEBAxEB/8QAFwAAAwEAAAAAAAAAAAAAAAAABQgJB//EABQQAQAAAAAAAAAAAAAAAAAAAAD/xAAWAQEBAQAAAAAAAAAAAAAAAAAJCAf/xAAUEQEAAAAAAAAAAAAAAAAAAAAA/+EAIkV4aWYAAE1NACoAAAAIAAEBEgADAAAAAQAGAAAAAAAA/9oADAMBAAIRAxEAPwBRyGJPJePNWCjjI0LsvIgXQcG+uxZwc6E3/9k="),
        // A PNG says it in a chunk of its own.
        Turned("png-turned-5", "image/png", 1, "iVBORw0KGgoAAAANSUhEUgAAAAIAAAADCAIAAAA2iEnWAAAAGmVYSWZNTQAqAAAACAABARIAAwAAAAEABQAAAAAAAOePUfQAAAAdSURBVHjaY7gjp/HhhAiDyDSbJo0FDCJRJ+Tk5ABQFQavOife/gAAAABJRU5ErkJggg=="),
        // A PNG says it in a chunk of its own.
        Turned("png-turned-6", "image/png", 1, "iVBORw0KGgoAAAANSUhEUgAAAAIAAAADCAIAAAA2iEnWAAAAGmVYSWZNTQAqAAAACAABARIAAwAAAAEABgAAAAAAANZnS2kAAAAdSURBVHjaYxCJOiEnJ8cgMs2mSWMBwx05jQ8nRAA88Qav7/XaRgAAAABJRU5ErkJggg=="),
        // After the picture's data that chunk is not read, and the picture is shown as it is stored.
        new("png-turned-late", "image/png", "iVBORw0KGgoAAAANSUhEUgAAAAIAAAADCAIAAAA2iEnWAAAAHUlEQVR42mMQiTohJyfHIDLNpkljAcMdOY0PJ0QAPPEGr+/12kYAAAAaZVhJZk1NACoAAAAIAAEBEgADAAAAAQAGAAAAAAAA1mdLaQAAAABJRU5ErkJggg==",
            2, 3, 0, [20, 90, 200, 255, 30, 30, 30, 255, 20, 150, 60, 255, 130, 40, 160, 255, 220, 30, 40, 255, 240, 200, 20, 255]),
    ];

    /// <summary>What Windows decodes only with an extension from its store, and the others always.</summary>
    public static readonly PictureCase[] WebP =
    [
        // WebP as it is most often written, with a loss.
        new("webp", "image/webp",
            "UklGRlwAAABXRUJQVlA4IFAAAADQBACdASogABAAPhkIg0EhBgEABABhLQATplCOBvAPwA/UD+AcgF2A/Sv+AAJysAD++X2//2Id/65X//oh9Bnphr+2jswxFizMOp/2t1mAAA==",
            32, 16, 3, [220, 30, 40, 255,  20, 90, 200, 255]),
        // WebP with no loss, and an alpha of its own.
        new("webp-lossless-alpha", "image/webp",
            "UklGRkoAAABXRUJQVlA4TD4AAAAvAkAAEC9AmG20Qdz3/C2nQSZtk78e5t/lCLJtNpHfn3IEkjZb8r35Az3iIbm+b0Eh2whw6F6BY7mI/sfwAg==",
            3, 2, 1, [255, 0, 0, 255,  0, 255, 0, 255,  0, 0, 255, 255,  10, 20, 30, 128,  255, 255, 255, 0,  40, 50, 60, 255]),
        // A WebP is shown as it is stored, whatever its EXIF says, as Chrome and Firefox do.
        new("webp-turned", "image/webp", "UklGRn4AAABXRUJQVlA4WAoAAAAIAAAAAQAAAgAAVlA4TD0AAAAvAYAAAC9AJm1TJfXPdOyuPiIBEkaQTe5zotvIAkz+QewONsAggpj/MOaYV+NUGyhkGwFO7R6RY7qI/kc/AEVYSUYaAAAATU0AKgAAAAgAAQESAAMAAAABAAYAAAAAAAA=",
            2, 3, 0, [20, 90, 200, 255, 30, 30, 30, 255, 20, 150, 60, 255, 130, 40, 160, 255, 220, 30, 40, 255, 240, 200, 20, 255]),
    ];

    /// <summary>A photograph as an iPhone stores one held upright, on its side in a HEIF, which says so in its container. Apple
    /// decodes it, Android from version 9, and Windows with an extension from its store. It keeps the colours at half the size,
    /// and Android 9 reads their whole range as the narrower one of video, so a colour is held to 20 of its 255.</summary>
    public static readonly PictureCase Heif = Turned("heif-turned-6", "image/heic", 16,
        "AAAAJGZ0eXBoZWljAAAAAG1pZjFNaVBybWlhZk1pSEJoZWljAAABhm1ldGEAAAAAAAAAIWhkbHIAAAAAAAAAAHBpY3QAAAAAAAAAAAAAAAAAAAAAJGRpbmYAAAAcZHJlZgAAAAAAAAABAAAADHVybCAAAAABAAAADnBpdG0AAAAAAAEAAAAjaWluZgAAAAAAAQAAABVpbmZlAgAAAAABAABodmMxAAAAAOZpcHJwAAAAxWlwY28AAAATY29scm5jbHgAAgACAAaAAAAADGNsbGkAywBAAAAAFGlzcGUAAAAAAAAAIAAAADAAAAAJaXJvdAMAAAAQcGl4aQAAAAADCAgIAAAAcWh2Y0MBA3AAAACwAAAAAAAe8AD8/fj4AAALA6AAAQAXQAEMAf//A3AAAAMAsAAAAwAAAwAecCShAAEAI0IBAQNwAAADALAAAAMAAAMAHqAUIEHAgxOIe5FlU3AgIGAIogABAAlEAcBghLIRFNkAAAAZaXBtYQAAAAAAAAABAAEGgQIDBYaEAAAAHmlsb2MAAAAARAAAAQABAAAAAQAAAboAAABiAAAAAW1kYXQAAAAAAAAAcgAAAF4oAa+jdzvVifiaP1/kz//6VG4jx/UrI/+tNJvtVnXTeJ///LdH+ULdu/8pkM7R+P1Z3sstR/Q1Va6/20fz4cU/oCZx63uI1LA+Y6qpX+jnJO8Mz84gNDcHjFL/rK+A") with { Blend = 2, Tolerance = 20 };

    /// <summary>A picture whose pixels are in a wider space than sRGB, and says so.</summary>
    public static readonly PictureCase WideGamut =
        // Pixels in Display P3, as a phone's camera writes them: the engine takes sRGB.
        new("png-wide-gamut", "image/png",
            "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAIAAAB7QOjdAAAA9WlDQ1B3aWRlAAB42mNgYPzCAAQsQJybV1IU5O6kEBEZpcD+ioERCMEgMbm4gAEv+HYNovayLgPpgDMltTgZSH8AYoPkgqISBgZGBSBbpbykAMR2AbJFioCOArIjQOx0CDsHxE6CsBvAakKCnIHsKUC2QjqEvQXEToKwr4DYuTmlyVB7QS7mSc0LDQbSQkAswxDOkMmQwpDKoMBQAiSLgSQDDvUcYPV+DPkMeQypoPBCDweEWPN9Bgbb/f///9+NEPPaz8Cw0ZyBgWsnQkzDgoFBkJuB4cTOgsSiRLAQMxAzpaUxMHxazsDAG8nAIHwBqCeaUnkAudRMu5Ol+rUAAAAPSURBVHjaYziRYtTQ0AAACnMC3xSGLxIAAAAASUVORK5CYII=",
            2, 1, 2, [215, 93, 31, 255,  128, 128, 128, 255]);

    /// <summary>
    /// Three blocks over two, each of a colour of its own and <paramref name="block"/> pixels a side, as they are SHOWN: not
    /// square, so a turn that is missing is another size, and no two corners alike, so one that is wrong is another picture.
    /// </summary>
    private static PictureCase Turned(string name, string mediaType, int block, string encoded)
    {
        byte[][] colors = [[220, 30, 40], [20, 150, 60], [20, 90, 200], [240, 200, 20], [130, 40, 160], [30, 30, 30]];
        var (width, height) = (3 * block, 2 * block);
        var expected = new byte[width * height * 4];
        for (var pixel = 0; pixel < width * height; pixel++)
        {
            colors[pixel % width / block + 3 * (pixel / width / block)].CopyTo(expected, pixel * 4);
            expected[pixel * 4 + 3] = 255;
        }
        return new PictureCase(name, mediaType, encoded, width, height, mediaType == "image/png" ? 0 : 3, expected);
    }

    /// <summary>A PNG that says it is 65,536 by 65,537 pixels, more than an array holds as RGBA (#1949).</summary>
    public const string TooLarge = "iVBORw0KGgoAAAANSUhEUgABAAAAAQABCAYAAACn2ONGAAAADElEQVR4nGNgoAwAAABAAAG3NHzvAAAAAElFTkSuQmCC";

    /// <summary>The first half of a photograph's file.</summary>
    public const string Cut = "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAMCAgMCAgMDAwMEAwMEBQgFBQQEBQoHBwYIDAoMDAsKCwsNDhIQDQ4RDgsLEBYQERMUFRUVDA8XGBYUGBIUFRT/2wBDAQMEBAUEBQkFBQkUDQsNFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBT/wAARCABAAEADASIAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUFBAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAECAxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVmZ2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq8vP09fb3+Pn6/9oADAMBAAIRAxEAPwDO/svwp8VbDxHfx3+sXLaP4fuEa5sHt7/VLyBpVW+1WJLqSZpXmgFvGGFyUiaZXU+cpSLoZLnU/DGg+LtbXxBLpuvmy05vF1xpklpdXumWM9rIbWJDLPDbpJC9ruBAWR43QtGsZj23/FXizw5rGiwwaZ4m8SX+l6VY3F0mm6PrVlcaHLMjvqEVvDPdWSRj7PcuFj3r8tvaAr80TRnG+EupQr4Q0rVNK8S65pWpeHZINamg06C8m0uxR7dsx29lE2baXZcDZbMZwVlmkNv5ZlSgDpQy6Br/AIK8Qaw+k6zereXOpWn/AAjotohqMAm0+WWSUOY7dHW0kaHzA8bJEtk87sUH2bmvGvxKstL8K6Nc+IbNtPs9";
}
