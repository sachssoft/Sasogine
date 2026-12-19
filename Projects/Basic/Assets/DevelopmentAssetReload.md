# Development asset reload

Enable explicitly through ApplicationConfiguration.EnableDevelopmentAssetReload, preferably only in debug builds. The integrated asset store is polled on the application thread before scene updates. Only local textures and compiled shader files are supported.

## Resource ownership

The asset owns its current runtime instance. A successful reload publishes InstanceChanged before disposing the previous instance. A failed build retains the previous instance and reports Error.

Consumers should retain the asset rather than its runtime instance and obtain the current instance before rendering. Consumers that cache borrowed instances must refresh them synchronously on InstanceChanged and unsubscribe when disposed.

Texture regions, frame sets, UI skin registrations and independently cloned shaders do not automatically follow replacement instances. Rebuild dependent regions and update their registrations before the previous texture is disposed. Independently owned shader clones must be recreated and disposed by their owners.

Do not enable reload for applications that cannot satisfy these lifetime requirements. Do not reload while a rendering batch is active. The service does not compile HLSL or monitor embedded resources.

## Verification

- Change a loaded local texture and verify both consumers see the replacement.
- Replace a file with invalid data and verify the previous instance remains usable.
- Restore valid data and verify recovery.
- Verify old GPU instances are disposed after successful replacement.
- Verify disabled configuration performs no automatic reload.
- Verify cached regions are rebuilt by their owners.
