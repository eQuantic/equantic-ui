using Microsoft.AspNetCore.Http;

namespace eQuantic.UI.Server;

/// <summary>
/// An editor of a page, as the app's code is told of it: when what it is served is made, and when who may ask is decided. An
/// authorization policy's handlers receive it as their resource.
/// </summary>
/// <param name="Name">The name it opened.</param>
/// <param name="Path">Which of the name's files it is about, as the page wrote it, or nothing. It is what a browser sent: compare it
/// with the files the app has, and never read a disk by it.</param>
/// <param name="HttpContext">The request that asks: the user, the cookies, the services. It ends with its answer, so what is made for
/// the editor keeps nothing of it.</param>
public sealed record CodeServerEditor(string Name, string Path, HttpContext HttpContext);
