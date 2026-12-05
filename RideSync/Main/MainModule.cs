using System;
using System.Collections.Generic;
using System.Text;
using RideSync.Dao;

namespace RideSync.Main
{
    public class MainModule
    {
        private readonly IRideSyncService _service;

        public MainModule()
        {
            _service = new RideSyncServiceImpl();
        }

        public void Run()
        {
            Console.WriteLine("===== RideSync Console Application =====");
        }
    }
}
