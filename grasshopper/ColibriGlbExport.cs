// #! csharp
// Design Explorer GLB export for Rhino 8 Grasshopper (C# Script component).
// Wire it beside the Colibri Aggregator so every Fly step also writes a GLB:
//   Meshes  <- display meshes (e.g. Karamba Beam View + Shell View "Mesh"), list access
//   Inputs  <- Colibri Iterator "Inputs" (the same wire as the Aggregator), list access
//   Folder  <- output folder for the .glb files
//   Write   <- the same Boolean Toggle as the Aggregator's "Write?"
// The file name joins the input values in Colibri's input order (spaces removed), e.g.
//   0_40_20_20_2000_Center.glb
// Short names keep paths below the Windows 260-character limit.
// Then run tools/link_glb.py to write a copy of the Colibri CSV with a threeD column.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Rhino;
using Rhino.Geometry;
using Grasshopper;
using Grasshopper.Kernel;

public class Script_Instance : GH_ScriptInstance
{
    private void RunScript(List<Mesh> Meshes, List<object> Inputs, string Folder, bool Write, ref object Status, ref object File)
    {
        var parts = new List<string>();
        foreach (var item in Inputs ?? new List<object>())
        {
            // Colibri input items print as "[Name,Value]".
            var s = (item == null ? "" : item.ToString()).Trim();
            if (s.StartsWith("[") && s.EndsWith("]")) s = s.Substring(1, s.Length - 2);
            var comma = s.LastIndexOf(',');
            if (comma < 0) continue;
            parts.Add(s.Substring(comma + 1).Replace(" ", ""));
        }
        if (parts.Count == 0) { Status = "No Colibri inputs connected."; return; }

        var name = string.Join("_", parts);
        foreach (var ch in Path.GetInvalidFileNameChars()) name = name.Replace(ch.ToString(), "");
        var path = string.IsNullOrWhiteSpace(Folder) ? name + ".glb" : Path.Combine(Folder, name + ".glb");
        File = path;

        if (!Write) { Status = "Write is off. Would write: " + name + ".glb"; return; }
        if (string.IsNullOrWhiteSpace(Folder)) { Status = "Set an output Folder."; return; }
        var meshes = (Meshes ?? new List<Mesh>()).Where(m => m != null && m.IsValid && m.Faces.Count > 0).ToList();
        if (meshes.Count == 0) { Status = "No valid meshes to export."; return; }

        Directory.CreateDirectory(Folder);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        using (var doc = RhinoDoc.CreateHeadless(null))
        {
            // Model units are kept so the glTF writer can scale to metres.
            doc.ModelUnitSystem = RhinoDocument.ModelUnitSystem;
            // A white, non-metallic render material lets mesh vertex colours (e.g. Karamba utilisation) show.
            // Without it the writer emits a black base colour.
            var material = new Rhino.DocObjects.Material { Name = "Display" };
            material.ToPhysicallyBased();
            material.PhysicallyBased.BaseColor = new Rhino.Display.Color4f(1f, 1f, 1f, 1f);
            material.PhysicallyBased.Metallic = 0;
            material.PhysicallyBased.Roughness = 0.7;
            var renderMaterial = Rhino.Render.RenderMaterial.FromMaterial(material, doc);
            doc.RenderMaterials.Add(renderMaterial);
            var attributes = new Rhino.DocObjects.ObjectAttributes { RenderMaterial = renderMaterial };
            foreach (var m in meshes) doc.Objects.AddMesh(m, attributes);
            var options = new Rhino.FileIO.FileGltfWriteOptions
            {
                MapZToY = true,
                ExportMaterials = true,
                ExportVertexColors = true,
                ExportVertexNormals = true,
                UseDracoCompression = true
            };
            if (!Rhino.FileIO.FileGltf.Write(path, doc, options)) { Status = "GLB export failed: " + path; return; }
        }
        Status = string.Format("Wrote {0}.glb ({1:F2} MB, {2} ms)", name, new FileInfo(path).Length / 1048576.0, sw.ElapsedMilliseconds);
    }
}
