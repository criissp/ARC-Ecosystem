# ARC Ecosystem · 0.0.3

Un ecosistema de escritorio para Windows inspirado en Liquid Glass: un centro de aplicaciones, controles rápidos, Dynamic Island, marco LED reactivo al audio y widgets de escritorio redimensionables. **Versión preliminar**, Windows 10/11 x64.

## Instalar

1. Descarga el ZIP de la versión desde **Releases** o clona este repositorio.
2. Descomprime y abre Windows PowerShell en la carpeta del proyecto. Ejecuta `powershell -File .\Install.ps1`. Si la política de ejecución de tu organización impide ejecutarlo, consulta al administrador; no desactives la protección.
3. Sigue los asistentes oficiales de instalación; abre **ARC Ecosystem** desde Inicio. Reinicia Seelen UI para aplicar el tema. ARC Island se puede iniciar al iniciar sesión.

El instalador usa WinGet para aplicaciones conocidas, y descargas oficiales con SHA-256 fijado para Norbanner, Rustify y Argus. No comparte cuentas, cachés ni archivos de música. Se requiere conexión a Internet; las aplicaciones mantienen sus propias cuentas, licencias, requisitos y marcas. ARC no está afiliado con estos proyectos ni con Apple o Marvel.

`-WhatIf` muestra la operación sin instalar; `-SkipDependencies` para quienes ya tienen las dependencias; `-NoStartup` o `-SkipSeelenTheme` para conservar esas opciones. Se respalda la configuración de Seelen antes de aplicar el tema. Para reproducir los ajustes específicos de Norbanner de ARC, usa `-UsePatchedNorbanner` con Git/Rust/MSVC/Visual Studio C++ Build Tools (compilación local; instrucciones en third-party/Norbanner). ARC Identity verifica los accesos e iconos de ARC al iniciar sesión y cada minuto; conserva una copia de los accesos duplicados del usuario fuera del menú Inicio. Si Rustify es una copia local sin firma digital, restaura los recursos de nombre e icono cuando el reproductor está cerrado, conservando la versión y una copia original. Usa el acceso ARC Music para recuperar la marca antes de abrirlo. Las aplicaciones firmadas, los paquetes de Microsoft Store y los nombres internos de terceros no se modifican. -NoStartup omite la tarea de restauración periódica.

## Componentes

| ARC | Motor o integración |
|---|---|
| Ecosystem / Island / Centro de control / LED | Código ARC (C# / WinForms / WPF) |
| Desktop | [Seelen UI](https://github.com/eythaann/Seelen-UI) |
| Widgets | [Norbanner 0.2.45](https://github.com/NobodyNot543/Norbanner) |
| Music | [Rustify 0.2.3](https://github.com/Davidonchik/rustify) (requiere tu propia cuenta) |
| Monitor | [Argus 0.10.1](https://github.com/Ray-lea/Argus) |
| Gaming | [Playnite](https://github.com/JosefNemec/Playnite) |
| AirDrop | [LocalSend](https://github.com/localsend/localsend) |
| Preview | [QuickLook](https://github.com/QL-Win/QuickLook) |
| Control | [Twinkle Tray](https://github.com/xanderfrangos/twinkle-tray) |
| Audio | [EarTrumpet](https://github.com/File-New-Project/EarTrumpet) |

- En **LED y widgets → Tamaño y posición**, selecciona y arrastra la esquina inferior derecha del widget. Esc cierra el editor.
- El tema es opcional y se integra con la instalación original de Seelen.
- Las aplicaciones se instalan desde los autores originales; no son todas proyectos desarrollados por ARC. No se redistribuyen sus binarios, imágenes de álbumes, bases de datos, credenciales, ni recursos de terceros no autorizados.

## Compilar / colaborar

Ejecuta `powershell -File .\Build.ps1` para compilar los cuatro ejecutables ARC con .NET Framework 4.8 y las API de Windows. Salida en `dist/`. Los cambios deliberados de versión deben actualizar VERSION, metadatos de Suite y CHANGELOG, pasar Build y pruebas, y publicarse como un commit y tag `vX.Y.Z`. El flujo de Releases genera el ZIP automáticamente al subir un tag; no sincroniza carpetas de usuario ni ejecutables modificados fuera del repositorio.

Ver [THIRD_PARTY.md](THIRD_PARTY.md) para créditos y condiciones. El código ARC original se publica bajo MIT; cada proyecto externo conserva su propia licencia.
