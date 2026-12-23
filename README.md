# DesignExplorer

Design Explore is a web application to make exploring multi-dimensional design space enjoying and meaningful!

## Run the modern prototype locally

From the repository root, run:

```powershell
python -m http.server 9527 --bind 127.0.0.1
```

Keep the terminal open and visit [http://127.0.0.1:9527/modern/](http://127.0.0.1:9527/modern/).
Opening the HTML file directly (`file://`) prevents the browser from fetching the study data.

Across the design space, correlation matrix, and radar profile, teal **IN** marks a Grasshopper input and purple **OUT** marks a performance output, followed by its name and unit (when available). Brush a design-space axis to filter the study: matching lines appear thicker, and the correlation matrix summarizes the filtered options. Its cell colors show correlation, not input or output type. Select a scatter point or gallery card to see its radar profile and exact values. Radar axes use the full study range, so filtering does not change the scale; non-numeric inputs appear in the detail table.

On wide screens, the ranked options scroll in the right-hand column beside the option detail. On smaller screens, the gallery stays below the charts and detail.

## Export 3D options from Grasshopper

The modern prototype prefers GLB and uses [Google's model-viewer](https://modelviewer.dev/) for orbit, zoom and rendering. Existing Spectacles JSON studies still work.

### With Colibri (recommended)

Colibri keeps driving the iterations and writing the CSV and PNGs. A Rhino 8 C# Script component, [`grasshopper/ColibriGlbExport.cs`](grasshopper/ColibriGlbExport.cs), writes one GLB per iteration in the same solution:

1. Add a **C# Script** component, paste the file's code, and create these parameters: inputs `Meshes` (list access, Mesh), `Inputs` (list access), `Folder` (string), and `Write` (bool); outputs `Status` and `File`.
2. Wire `Meshes` to the display meshes. For Karamba3D, use **Beam View** and **Shell View** `Mesh`, not the analysis model. Wire `Inputs` to the Colibri Iterator's `Inputs`, the same wire used by the Aggregator. Wire `Write` to the Aggregator's **Write?** toggle.
3. Run Colibri as usual. Each iteration writes a Draco-compressed GLB, scaled to metres and Y-up, with Karamba's colours. Files are named after the input values in Colibri's order, for example `0_40_20_20_2000_Center.glb`, which keeps paths short. Leave `Write` off while editing by hand, or files are overwritten.
4. Write a linked copy of the CSV; the Colibri CSV is left unchanged. In Grasshopper, add a second C# Script component with [`grasshopper/ColibriGlbLink.cs`](grasshopper/ColibriGlbLink.cs), inputs `ColibriFolder` (string), `GlbFolder` (string) and `Run` (bool), and outputs `Status` and `Csv`. Wire the Aggregator's and exporter's folder panels and a **Button**, then press it after the run. Alternatively, from a terminal:

   ```powershell
   python tools\link_glb.py <colibri-folder>\data.csv <colibri-folder>\models
   ```

   This writes `data_with_3d.csv` beside Colibri's CSV. The script matches each row's `in:` values to a GLB and fills a relative `threeD` path. Rows without a GLB stay empty and fall back to the image. Pass a third path to save elsewhere; relative `img` paths are then rewritten so images still resolve.

The **Tokio Marine (2D + 3D)** study uses this workflow for 96 options. Its deployable dataset is in [`design_explorer_data/TokioMarineFull/`](design_explorer_data/TokioMarineFull/); keep its CSV, `images/`, and `models/` together so the relative asset links work on GitHub Pages.

### Single options by hand

1. Bake the display meshes for one iteration into Rhino.
2. Select them and use **File → Export Selected → GL Transmission Format (`.glb`)** in Rhino 8 with **Map Rhino Z to glTF Y**.
3. Add the GLB path, relative to the CSV, to that row's `threeD` column.

```csv
Description,in:Depth [mm],out:Weight [ton],img,threeD
Option 001,400,18,images/option-001.png,models/option-001.glb
```

In the option panel, use **2D** or **3D**, **Fit model**, or **Full screen**. If the 3D file is missing or fails to load, the panel reports the error and keeps the image available. For remotely hosted GLB files, the host must allow browser requests from the app's origin.

## Design Explorer is built on top of these plugins and web technologies:
### [Bootstrap template with side bar](http://getbootstrap.com/)
### [D3 Parallel coordinates](https://syntagmatic.github.io/parallel-coordinates/)
### [D3js](http://d3js.org/)
### [Ion.Range Slider](http://ionden.com/a/plugins/ion.rangeSlider/en.html)
### [jQuery Star Rating Plugin](http://www.fyneworks.com/jquery/star-rating/)
### [Pace](http://github.hubspot.com/pace/docs/welcome/)
### [Radar Chart](https://github.com/alangrafu/radar-chart-d3)
### [Spectacles](https://github.com/tt-acm/Spectacles.WebViewer) - 3D viewer
### [Scatter-matrix Chart](https://github.com/benjiec/scatter-matrix)
