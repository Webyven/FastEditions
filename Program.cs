using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace ImageInverter
{
	static class Program
	{
		[STAThread]
		static void Main(string[] args)
		{
			if (args.Length == 0) return;

			// Detectar modo
			string mode = "invertir"; // default
			if (args[0].StartsWith("--"))
			{
				mode = args[0].Substring(2).ToLower(); // "--blanco" o "--negro"
				args = args[1..]; // resto son archivos
			}

			foreach (var path in args)
			{
				try
				{
					if (mode == "blanco" || mode == "negro")
						SuperponerColor(path, mode);
					else
						InvertirImagen(path);
				}
				catch { /* Silencioso */ }
			}
		}

		static void InvertirImagen(string path)
		{
			using (Bitmap bmp = new Bitmap(path))
			{
				Rectangle rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
				BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadWrite, bmp.PixelFormat);

				int bytesPerPixel = Image.GetPixelFormatSize(bmp.PixelFormat) / 8;
				int byteCount = data.Stride * bmp.Height;
				byte[] pixels = new byte[byteCount];

				Marshal.Copy(data.Scan0, pixels, 0, byteCount);

				for (int y = 0; y < bmp.Height; y++)
				{
					int offset = y * data.Stride;
					for (int x = 0; x < bmp.Width; x++)
					{
						int index = offset + x * bytesPerPixel;

						if (bytesPerPixel >= 3) // soporta 24 o 32 bits
						{
							pixels[index] = (byte)(255 - pixels[index]);     // B
							pixels[index + 1] = (byte)(255 - pixels[index + 1]); // G
							pixels[index + 2] = (byte)(255 - pixels[index + 2]); // R
						}
					}
				}

				Marshal.Copy(pixels, 0, data.Scan0, byteCount);
				bmp.UnlockBits(data);

				GuardarConSufijo(bmp, path, " Inverted");
			}
		}

		static void SuperponerColor(string path, string mode)
		{
			using (Bitmap bmp = new Bitmap(path))
			{
				Rectangle rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
				BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadWrite, bmp.PixelFormat);

				int bytesPerPixel = Image.GetPixelFormatSize(bmp.PixelFormat) / 8;
				int byteCount = data.Stride * bmp.Height;
				byte[] pixels = new byte[byteCount];

				Marshal.Copy(data.Scan0, pixels, 0, byteCount);

				byte r = (mode == "blanco") ? (byte)255 : (byte)0;
				byte g = r;
				byte b = r;

				for (int y = 0; y < bmp.Height; y++)
				{
					int offset = y * data.Stride;
					for (int x = 0; x < bmp.Width; x++)
					{
						int index = offset + x * bytesPerPixel;

						if (bytesPerPixel == 4) // formato con alpha
						{
							byte alpha = pixels[index + 3];
							if (alpha > 0) // píxel no transparente
							{
								pixels[index] = b;
								pixels[index + 1] = g;
								pixels[index + 2] = r;
								// alpha queda igual
							}
						}
						else
						{
							// imagen sin transparencia: colorear todo
							pixels[index] = b;
							pixels[index + 1] = g;
							pixels[index + 2] = r;
						}
					}
				}

				Marshal.Copy(pixels, 0, data.Scan0, byteCount);
				bmp.UnlockBits(data);

				string sufijo = mode == "blanco" ? " White" : " Black";
				GuardarConSufijo(bmp, path, sufijo);
			}
		}

		static void GuardarConSufijo(Bitmap bmp, string path, string sufijo)
		{
			string salida = Path.Combine(
				Path.GetDirectoryName(path)!,
				Path.GetFileNameWithoutExtension(path) + sufijo +
				Path.GetExtension(path)
			);
			bmp.Save(salida);
		}
	}
}
