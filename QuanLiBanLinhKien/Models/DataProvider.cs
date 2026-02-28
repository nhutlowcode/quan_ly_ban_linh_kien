using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLiBanLinhKien.Models
{
    public class DataProvider
    {
        private static DataProvider _ins;
        public static DataProvider Ins
        {
            get
            {
                if (_ins == null)
                {
                    _ins = new DataProvider();
                }
                return _ins;
            }
            set
            {
                _ins = value;
            }
        }

        private QuanLiLinhKienContext _db;
        public QuanLiLinhKienContext Db
        {
            get
            {
                if (_db == null)
                {
                    _db = new QuanLiLinhKienContext();
                }
                return _db;
            }
        }

        private DataProvider() { }
    }
}
