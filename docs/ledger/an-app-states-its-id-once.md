- **2026-12-23 · A native app states its id once** ([#2798](https://github.com/eQuantic/equantic-ui/issues/2798)). The
  Mac's bundle read `EqBundleId` and the phones .NET's `ApplicationId`, so an app that stated one had two ids, and the one
  `dotnet new equantic-native` makes, which states neither, built for the Mac and stopped on the iPhone. `EqBundleId` is
  the id everywhere now, `ApplicationId` is given the same value and is read when it is the only one stated, two different
  ones stop the build (EQ4014), and an app with none has a default in the letters both systems take, of which a build that
  is not Debug warns (EQ4015).
