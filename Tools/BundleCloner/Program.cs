using AssetsTools.NET;
using AssetsTools.NET.Extra;
using AssetsTools.NET.Texture;

// Inspects poster bundles and clones one with a new picture

if (args.Length == 0)
{
    Console.WriteLine("usage: inspect <bundle> [exportDir] | clone <src> <dst> <newKey> <png> [textureName]");
    return 1;
}

return args[0] switch
{
    "inspect" => Inspect(args[1], args.Length > 2 ? args[2] : null),
    "clone" => Clone(args[1], args[2], args[3], args[4], args.Length > 5 ? args[5] : null),
    _ => 1
};

static int Inspect(string path, string? exportDir)
{
    var am = new AssetsManager();
    var bun = am.LoadBundleFile(path, true);
    Console.WriteLine($"Bundle: {Path.GetFileName(path)}  unity={bun.file.Header.EngineVersion}");
    var dirInfos = bun.file.BlockAndDirInfo.DirectoryInfos;
    for (int i = 0; i < dirInfos.Count; i++)
        Console.WriteLine($"  entry[{i}] {dirInfos[i].Name} size={dirInfos[i].DecompressedSize} serialized={bun.file.IsAssetsFile(i)}");

    for (int i = 0; i < dirInfos.Count; i++)
    {
        if (!bun.file.IsAssetsFile(i)) continue;
        var afi = am.LoadAssetsFileFromBundle(bun, i, false);
        Console.WriteLine($"  [{dirInfos[i].Name}] typeTree={afi.file.Metadata.TypeTreeEnabled} externals={afi.file.Metadata.Externals.Count}");
        foreach (var ext in afi.file.Metadata.Externals)
            Console.WriteLine($"     ext: {ext.PathName}");
        foreach (var info in afi.file.AssetInfos)
        {
            var type = (AssetClassID)info.TypeId;
            var bf = am.GetBaseField(afi, info);
            string name = bf["m_Name"].IsDummy ? "" : bf["m_Name"].AsString;
            switch (type)
            {
                case AssetClassID.AssetBundle:
                    Console.WriteLine($"    AssetBundle name={name} m_AssetBundleName={bf["m_AssetBundleName"].AsString}");
                    foreach (var c in bf["m_Container.Array"].Children)
                        Console.WriteLine($"       container: {c["first"].AsString} -> pathId {c["second.asset.m_PathID"].AsLong}");
                    foreach (var d in bf["m_Dependencies.Array"].Children)
                        Console.WriteLine($"       dep: {d.AsString}");
                    break;
                case AssetClassID.Texture2D:
                    var tf = TextureFile.ReadTextureFile(bf);
                    Console.WriteLine($"    Texture2D #{info.PathId} '{name}' {tf.m_Width}x{tf.m_Height} fmt={(TextureFormat)tf.m_TextureFormat} mips={tf.m_MipCount} stream='{tf.m_StreamData.path}' off={tf.m_StreamData.offset} size={tf.m_StreamData.size}");
                    if (exportDir != null)
                    {
                        Directory.CreateDirectory(exportDir);
                        var data = tf.FillPictureDataFromBundle(bun) ? tf.pictureData : tf.FillPictureData(afi);
                        var outPath = Path.Combine(exportDir, $"{name}_{info.PathId}.png");
                        if (data != null && tf.DecodeTextureImage(data, outPath, ImageExportType.Png, 90))
                            Console.WriteLine($"       exported {outPath}");
                    }
                    break;
                case AssetClassID.Material:
                    Console.WriteLine($"    Material #{info.PathId} '{name}'");
                    foreach (var t in bf["m_SavedProperties.m_TexEnvs.Array"].Children)
                    {
                        var pid = t["second.m_Texture.m_PathID"].AsLong;
                        if (pid != 0)
                            Console.WriteLine($"       {t["first"].AsString} -> file {t["second.m_Texture.m_FileID"].AsInt} pathId {pid} scale=({t["second.m_Scale.x"].AsFloat},{t["second.m_Scale.y"].AsFloat})");
                    }
                    break;
                case AssetClassID.Mesh:
                    Console.WriteLine($"    Mesh #{info.PathId} '{name}' extent=({bf["m_LocalAABB.m_Extent.x"].AsFloat:0.###},{bf["m_LocalAABB.m_Extent.y"].AsFloat:0.###},{bf["m_LocalAABB.m_Extent.z"].AsFloat:0.###})");
                    DumpMesh(bf, bun);
                    break;
                case AssetClassID.GameObject:
                    Console.WriteLine($"    GameObject #{info.PathId} '{name}'");
                    break;
                default:
                    Console.WriteLine($"    {type} #{info.PathId} '{name}'");
                    break;
            }
        }
    }
    return 0;
}

static int Clone(string src, string dst, string newKey, string pngPath, string? textureName)
{
    var am = new AssetsManager();
    var bun = am.LoadBundleFile(src, true);
    var dirInfos = bun.file.BlockAndDirInfo.DirectoryInfos;

    int assetsIndex = Enumerable.Range(0, dirInfos.Count).First(i => bun.file.IsAssetsFile(i));
    var afi = am.LoadAssetsFileFromBundle(bun, assetsIndex, false);
    var afile = afi.file;

    // New bundle name so it never clashes with the original
    string oldCab = dirInfos[assetsIndex].Name;
    string newCab = "CAB-" + Convert.ToHexString(System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(newKey))).ToLowerInvariant();
    Console.WriteLine($"CAB: {oldCab} -> {newCab}");

    // Rename the texture data files too
    var renames = new Dictionary<string, string>();
    for (int i = 0; i < dirInfos.Count; i++)
        if (dirInfos[i].Name.StartsWith(oldCab))
            renames[dirInfos[i].Name] = newCab + dirInfos[i].Name.Substring(oldCab.Length);

    // Load the new picture
    var img = StbImageSharp.ImageResult.FromMemory(File.ReadAllBytes(pngPath), StbImageSharp.ColorComponents.RedGreenBlueAlpha);

    string oldKey = "";
    string oldStem = "";
    foreach (var info in afile.AssetInfos)
    {
        var type = (AssetClassID)info.TypeId;
        var bf = am.GetBaseField(afi, info);

        if (type == AssetClassID.AssetBundle)
        {
            oldKey = bf["m_AssetBundleName"].AsString;
            oldStem = Path.GetFileNameWithoutExtension(oldKey);
            string newStem = Path.GetFileNameWithoutExtension(newKey);
            bf["m_Name"].AsString = newKey;
            bf["m_AssetBundleName"].AsString = newKey;
            foreach (var c in bf["m_Container.Array"].Children)
            {
                var k = c["first"].AsString;
                c["first"].AsString = k.Replace(oldStem, newStem);
                Console.WriteLine($"container: {k} -> {c["first"].AsString}");
            }
            info.SetNewData(bf);
        }
        else if (type == AssetClassID.Texture2D || type == AssetClassID.Mesh)
        {
            // Point streamed data at the renamed file
            var sd = bf["m_StreamData"];
            if (!sd.IsDummy && sd["path"].AsString.Contains(oldCab))
            {
                sd["path"].AsString = sd["path"].AsString.Replace(oldCab, newCab);
                info.SetNewData(bf);
            }
            if (type != AssetClassID.Texture2D) continue;

            var name = bf["m_Name"].AsString;
            bool isTarget = textureName != null ? name == textureName : false;
            if (!isTarget) continue;

            var tf = TextureFile.ReadTextureFile(bf);
            int w = tf.m_Width, h = tf.m_Height;
            Console.WriteLine($"replacing texture '{name}' ({w}x{h} {(TextureFormat)tf.m_TextureFormat}, mips {tf.m_MipCount}) with {img.Width}x{img.Height} PNG");

            var top = Resize(img.Data, img.Width, img.Height, w, h);
            // Unity stores textures upside down
            top = FlipVertically(top, w, h);

            // Build the mip chain
            var mips = new List<byte[]> { top };
            int mw = w, mh = h;
            while (mw > 1 || mh > 1)
            {
                var prev = mips[^1];
                int nw = Math.Max(1, mw / 2), nh = Math.Max(1, mh / 2);
                mips.Add(Downsample(prev, mw, mh, nw, nh));
                mw = nw; mh = nh;
            }
            int mipCount = tf.m_MipCount > 1 ? mips.Count : 1;
            var all = mips.Take(mipCount).SelectMany(m => m).ToArray();

            tf.SetPictureData(all, w, h, TextureFormat.RGBA32, mipCount);
            tf.m_StreamData.offset = 0;
            tf.m_StreamData.size = 0;
            tf.m_StreamData.path = "";
            tf.WriteTo(bf);
            info.SetNewData(bf);
        }
    }

    // Save the changes and repack the bundle
    var assetsBytes = new MemoryStream();
    afile.Write(new AssetsFileWriter(assetsBytes));

    var dirInfo = dirInfos[assetsIndex];
    dirInfo.SetNewData(assetsBytes.ToArray());
    foreach (var d in dirInfos)
        if (renames.TryGetValue(d.Name, out var nn)) d.Name = nn;

    var tmp = new MemoryStream();
    bun.file.Write(new AssetsFileWriter(tmp));
    var uncompressed = new MemoryStream(tmp.ToArray());

    var newBun = new AssetBundleFile();
    newBun.Read(new AssetsFileReader(uncompressed));
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(dst))!);
    using (var w = new AssetsFileWriter(dst)) newBun.Pack(w, AssetBundleCompressionType.LZ4);
    newBun.Close();

    Console.WriteLine($"wrote {dst} ({new FileInfo(dst).Length} bytes); old key {oldKey}");
    return 0;
}

static void DumpMesh(AssetTypeValueField bf, BundleFileInstance bun)
{
    var vd = bf["m_VertexData"];
    int count = (int)vd["m_VertexCount"].AsUInt;
    var channels = vd["m_Channels.Array"].Children.Select(c => (stream: c["stream"].AsByte, offset: c["offset"].AsByte, format: c["format"].AsByte, dim: c["dimension"].AsByte & 0xF)).ToList();
    var data = vd["m_DataSize"].AsByteArray;
    if (data.Length == 0)
    {
        var sd = bf["m_StreamData"];
        string p = sd["path"].AsString;
        string entryName = p.Substring(p.LastIndexOf('/') + 1);
        int idx = bun.file.BlockAndDirInfo.DirectoryInfos.FindIndex(d => d.Name == entryName);
        if (idx < 0) { Console.WriteLine($"       (stream {p} not found)"); return; }
        bun.file.GetFileRange(idx, out long start, out long _);
        var r = bun.file.DataReader;
        r.Position = start + (long)sd["offset"].AsULong;
        data = r.ReadBytes((int)sd["size"].AsUInt);
    }
    int FmtSize(int f) => f switch { 0 => 4, 1 => 2, 2 => 1, 3 => 1, 4 => 2, 5 => 2, 6 => 1, 7 => 1, 8 => 2, 9 => 2, 10 => 4, 11 => 4, _ => 4 };
    int streams = channels.Max(c => c.stream) + 1;
    var strides = new int[streams];
    foreach (var c in channels) if (c.dim > 0) strides[c.stream] = Math.Max(strides[c.stream], c.offset + FmtSize(c.format) * c.dim);
    var starts = new int[streams];
    int pos = 0;
    for (int s = 0; s < streams; s++) { starts[s] = pos; pos += strides[s] * count; pos = (pos + 15) & ~15; }
    float Read(int s, int off, int fmt, int v, int k)
    {
        int at = starts[s] + v * strides[s] + off + k * FmtSize(fmt);
        return fmt == 0 ? BitConverter.ToSingle(data, at) : (float)BitConverter.ToHalf(data, at);
    }
    void Bounds(int ch, string label)
    {
        if (ch >= channels.Count || channels[ch].dim == 0) return;
        var c = channels[ch];
        for (int k = 0; k < Math.Min(c.dim, 3); k++)
        {
            float mn = float.MaxValue, mx = float.MinValue;
            for (int v = 0; v < count; v++) { var x = Read(c.stream, c.offset, c.format, v, k); mn = Math.Min(mn, x); mx = Math.Max(mx, x); }
            Console.WriteLine($"       {label}[{k}] {mn:0.####} .. {mx:0.####}");
        }
    }
    Console.WriteLine($"       verts={count}");
    Bounds(0, "pos");
    Bounds(4, "uv0");
}

static byte[] Resize(byte[] src, int sw, int sh, int dw, int dh)
{
    // Smooth resize
    var dst = new byte[dw * dh * 4];
    for (int y = 0; y < dh; y++)
    {
        float fy = (y + 0.5f) * sh / dh - 0.5f;
        int y0 = Math.Clamp((int)Math.Floor(fy), 0, sh - 1), y1 = Math.Min(y0 + 1, sh - 1);
        float ty = Math.Clamp(fy - y0, 0, 1);
        for (int x = 0; x < dw; x++)
        {
            float fx = (x + 0.5f) * sw / dw - 0.5f;
            int x0 = Math.Clamp((int)Math.Floor(fx), 0, sw - 1), x1 = Math.Min(x0 + 1, sw - 1);
            float tx = Math.Clamp(fx - x0, 0, 1);
            for (int c = 0; c < 4; c++)
            {
                float a = src[(y0 * sw + x0) * 4 + c], b = src[(y0 * sw + x1) * 4 + c];
                float d = src[(y1 * sw + x0) * 4 + c], e = src[(y1 * sw + x1) * 4 + c];
                float v = (a + (b - a) * tx) * (1 - ty) + (d + (e - d) * tx) * ty;
                dst[(y * dw + x) * 4 + c] = (byte)Math.Clamp(Math.Round(v), 0, 255);
            }
        }
    }
    return dst;
}

static byte[] Downsample(byte[] src, int sw, int sh, int dw, int dh)
{
    var dst = new byte[dw * dh * 4];
    for (int y = 0; y < dh; y++)
        for (int x = 0; x < dw; x++)
            for (int c = 0; c < 4; c++)
            {
                int sum = 0, n = 0;
                for (int yy = y * 2; yy < Math.Min(y * 2 + 2, sh); yy++)
                    for (int xx = x * 2; xx < Math.Min(x * 2 + 2, sw); xx++) { sum += src[(yy * sw + xx) * 4 + c]; n++; }
                dst[(y * dw + x) * 4 + c] = (byte)(sum / n);
            }
    return dst;
}

static byte[] FlipVertically(byte[] src, int w, int h)
{
    var dst = new byte[src.Length];
    int row = w * 4;
    for (int y = 0; y < h; y++)
        Buffer.BlockCopy(src, y * row, dst, (h - 1 - y) * row, row);
    return dst;
}
