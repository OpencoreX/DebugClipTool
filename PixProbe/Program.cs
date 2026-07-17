using System.Reflection;
using Tesseract;

foreach (var m in typeof(Pix).GetMethods(BindingFlags.Public | BindingFlags.Static))
{
    Console.WriteLine(m);
}

foreach (var m in typeof(BitmapHelper).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance))
{
    Console.WriteLine("BitmapHelper: " + m);
}
