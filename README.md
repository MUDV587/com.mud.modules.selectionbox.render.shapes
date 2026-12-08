# MUD.Modules.SelectionBox.Render.Shapes

Optional thin adapter rendering `SelectionBoxSnapshot` with [Shapes](https://acegikmo.com/shapes/) (`com.acegikmo.shapes`, tested against `4.5.1`).

## Requirements

This package is **not self-contained**. Install **Shapes** first so an assembly named `ShapesRuntime` and namespace `Shapes` are available (e.g. `Assets/Shapes`, package `com.acegikmo.shapes`, or your Shapes install method). `package.json` intentionally does **not** add a hard `com.acegikmo.shapes` dependency because Shapes is optional third-party software; do not add this package unless Shapes is installed. Requires `com.mud.modules.selectionbox.core`.
