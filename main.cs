using System.Text;

namespace Pos
{
    internal static class Program
    {
        private static void Main(string[] args)
        {
            Console.InputEncoding = Encoding.UTF8;
            Console.OutputEncoding = Encoding.UTF8;
            Menu menu = new Menu(new Journal(), Console.In, Console.Out);
            if (args.Length > 0 && args[0] == "--demo")
            {
                menu.RunDemo();
            }
            else
            {
                menu.Run();
            }
        }
    }
}
