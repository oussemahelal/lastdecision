# Unity Mobile Optimization Standards

## 1. Performance Targets
- Target stable 60 FPS where supported.
- Support 30 FPS on lower-end devices when appropriate.
- Prioritize consistent frame times over peak FPS.
- Profile before implementing complex optimizations.
- Test performance on physical devices.
- Never assume Unity Editor performance represents mobile performance.

## 2. CPU Optimization
- Avoid unnecessary Update() and FixedUpdate() methods.
- Avoid expensive calculations inside frequently executed methods.
- Cache component references.
- Avoid frequent runtime object searches.
- Minimize unnecessary physics calculations.
- Use event-driven architecture instead of continuous polling where appropriate.
- Avoid unnecessary LINQ operations in gameplay loops.

## 3. Memory Management
- Minimize garbage collection allocations.
- Avoid frequent Instantiate() and Destroy() operations.
- Implement object pooling for frequently reused objects.
- Avoid unnecessary string allocations.
- Reuse collections where practical.
- Release unused assets when appropriate.
- Avoid holding unnecessary references to large assets.
- Monitor managed and native memory usage.

## 4. Graphics Optimization
- Use URP when suitable for the project.
- Optimize texture dimensions and compression.
- Use appropriate texture formats for target platforms.
- Reduce unnecessary draw calls.
- Use GPU instancing where appropriate.
- Minimize transparent materials and overdraw.
- Optimize shaders for mobile GPUs.
- Use appropriate lighting and shadow settings.
- Avoid unnecessary post-processing effects.
- Use mipmaps for suitable 3D textures.

## 5. Asset Optimization
- Compress audio assets appropriately.
- Optimize mesh complexity.
- Avoid unnecessarily large textures.
- Load assets when needed rather than loading everything at startup.
- Consider Addressables for projects with large or downloadable asset collections.
- Use asset bundles or other supported loading strategies only when justified.

## 6. Battery and Thermal Management
- Avoid unnecessary background processing.
- Reduce frame rate when the game is paused or inactive.
- Avoid unnecessary animations and particle systems.
- Limit expensive operations running continuously.
- Consider thermal throttling on older devices.
- Use Application.targetFrameRate appropriately.
- Avoid unnecessarily high rendering resolutions.

## 7. Android Optimization
- Prefer Android App Bundle (AAB) for Google Play distribution.
- Support ARM64 for production builds.
- Consider IL2CPP for release builds.
- Configure managed code stripping carefully.
- Verify minimum and target Android API levels.
- Optimize application size.
- Test on multiple Android devices.
- Validate permissions and Android manifest configuration.

## 8. iOS Optimization
- Respect iOS memory constraints.
- Test on physical iPhones and iPads.
- Handle application backgrounding and resuming.
- Optimize assets for Apple hardware.
- Verify required iOS permissions.
- Test different device resolutions and aspect ratios.

## 9. Profiling
- Use Unity Profiler to identify bottlenecks.
- Monitor CPU and GPU usage.
- Monitor memory allocations.
- Monitor garbage collection.
- Check rendering statistics.
- Profile development builds on real devices.
- Optimize based on measured results, not assumptions.

## 10. Important
- Never sacrifice maintainability for premature optimization.
- Never introduce complex optimization systems without justification.
- Prioritize stable gameplay and predictable memory consumption.
- Always consider low-end devices.