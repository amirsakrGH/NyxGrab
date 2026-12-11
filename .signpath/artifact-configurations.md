# SignPath artifact configurations

Paste these into the SignPath project "NyxGrab" (Artifact configurations). GitHub uploads each file
inside a zip, so both start with `<zip-file>`.

`app`: signs NyxGrab.exe before it goes into the portable zip and the installer.

```xml
<?xml version="1.0" encoding="utf-8"?>
<artifact-configuration xmlns="http://signpath.io/artifact-configuration/v1">
  <zip-file>
    <pe-file path="NyxGrab.exe" product-name="NyxGrab">
      <authenticode-sign/>
    </pe-file>
  </zip-file>
</artifact-configuration>
```

`installer`: signs the Inno Setup installer.

```xml
<?xml version="1.0" encoding="utf-8"?>
<artifact-configuration xmlns="http://signpath.io/artifact-configuration/v1">
  <zip-file>
    <pe-file path="NyxGrab-Setup-*.exe" product-name="NyxGrab">
      <authenticode-sign/>
    </pe-file>
  </zip-file>
</artifact-configuration>
```
