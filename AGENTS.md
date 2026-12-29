# Filomena

Desarrollamos **Filomena**, un juego 2D en Unity 6.0 LTS (`6000.0.85f2`), con URP 2D y el nuevo Input System.

## Reglas del proyecto

- Crea todo el código C# exclusivamente en `Assets/Scripts/` o sus subcarpetas.
- Queda prohibido modificar o borrar archivos `.meta`, `.unity` o `.prefab` en cualquier parte del proyecto.
- Queda prohibido modificar o borrar la carpeta `ProjectSettings/` o cualquiera de sus contenidos.

## Commits de recursos de Unity

- Al importar sprites, crear prefabs o editar escenas en una tarea autorizada, incluye en el mismo commit cada recurso y su `.meta` generado o actualizado por Unity. Incluye también los `.meta` de las carpetas nuevas.
- Si el `.meta` ya está versionado y sigue intacto, conserva su GUID sin modificarlo. Si falta, espera a que Unity lo genere antes de hacer el commit.
- Separa los cambios de arte y escenas de las refactorizaciones de código. Revisa los archivos preparados con `git diff --cached --name-status`.
- Antes de cada commit de recursos, comprueba que `git check-ignore -v -- Library/` confirme la exclusión y que `git ls-files -- Library/` no devuelva archivos.
