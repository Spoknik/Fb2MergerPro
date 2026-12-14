using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Fb2MergerPro
{
    /// <summary>
    /// Містить простори імен та константи стандарту FictionBook 2.0.
    /// </summary>
    internal static class Fb2Constants
    {
        public const string FictionBookNamespaceUri = "http://www.gribuser.ru/xml/fictionbook/2.0";
        public const string XlinkNamespaceUri = "http://www.w3.org/1999/xlink";

        public static readonly XNamespace Fb = FictionBookNamespaceUri;
        public static readonly XNamespace Xlink = XlinkNamespaceUri;

        public const int StreamBufferSize = 65536; // 64 КБ буфер для швидкого потокового читання/запису
        public const int MaxSafeFileNameLength = 150;
        public const int MaxWindowsPathLength = 250;
    }
}
