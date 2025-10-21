using System;

namespace WpfApp1
{
    // Обёртка-сиинглтон вокруг сгенерированного Aksenova_DB_StudentEntities
    public static class Entities
    {
        private static Aksenova_DB_StudentEntities _context;
        public static Aksenova_DB_StudentEntities GetContext()
        {
            if (_context == null)
                _context = new Aksenova_DB_StudentEntities();
            return _context;
        }
    }
}
