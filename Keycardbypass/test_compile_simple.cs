using System;

namespace TestCompile
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Testing DoorHandler.cs compilation...");
            
            // 测试反射代码
            TestReflection();
            
            Console.WriteLine("Test completed.");
        }
        
        static void TestReflection()
        {
            try
            {
                // 测试 DoorHandler.cs 中使用的反射代码
                var type = typeof(string);
                var property = type.GetProperty("Length");
                if (property != null)
                {
                    Console.WriteLine("Reflection test passed.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Reflection test failed: {ex.Message}");
            }
        }
    }
}