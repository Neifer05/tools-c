using System;
using System.IO;
using System.Text;
using System.Windows.Media.Imaging;

private static byte[] ConvertPngToIco(string pngPath)
{
    // BitmapDecoder carga el PNG y nos permite trabajar con su primer fotograma.
    BitmapDecoder decoder = BitmapDecoder.Create(
        new Uri(pngPath, UriKind.Absolute),
        BitmapCreateOptions.PreservePixelFormat,
        BitmapCacheOption.OnLoad);

    BitmapSource source = decoder.Frames[0];

    // El formato ICO admite una dimensión máxima de 256 píxeles por lado.
    if (source.PixelWidth > 256 || source.PixelHeight > 256)
    {
        throw new ArgumentException(
            "La imagen debe tener como máximo 256 píxeles de ancho y alto.",
            nameof(pngPath));
    }

    // El contenido de una entrada ICO moderna puede ser un PNG completo.
    byte[] pngBytes;
    using (MemoryStream pngStream = new MemoryStream())
    {
        PngBitmapEncoder encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        encoder.Save(pngStream);
        pngBytes = pngStream.ToArray();
    }

    using (MemoryStream icoStream = new MemoryStream())
    {
        // leaveOpen evita que BinaryWriter cierre el MemoryStream antes de leerlo.
        using (BinaryWriter writer =
            new BinaryWriter(icoStream, Encoding.UTF8, true))
        {
            // Cabecera del archivo ICO: reservado, tipo (1) y número de imágenes.
            writer.Write((short)0);
            writer.Write((short)1);
            writer.Write((short)1);

            // Entrada del directorio. El valor 0 representa 256 píxeles.
            writer.Write((byte)(source.PixelWidth == 256 ? 0 : source.PixelWidth));
            writer.Write((byte)(source.PixelHeight == 256 ? 0 : source.PixelHeight));
            writer.Write((byte)0); // Paleta: no se usa porque el contenido es PNG.
            writer.Write((byte)0); // Reservado.
            writer.Write((short)1); // Planos de color.
            writer.Write((short)32); // Profundidad de color.
            writer.Write(pngBytes.Length); // Tamaño del contenido PNG.

            // El encabezado ICO ocupa 6 bytes y la entrada ocupa 16 bytes.
            writer.Write(22);

            // Se añade el PNG completo después del directorio.
            writer.Write(pngBytes);
        }

        return icoStream.ToArray();
    }
}