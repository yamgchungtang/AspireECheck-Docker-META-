using NLog;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
#pragma warning disable SYSLIB0014 // 類型或成員已經過時

namespace NIAdminV1.Common
{
    public class FTPRelated
    {
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        readonly string host = "ftp://192.168.1.103:24";
        readonly string UserId = "VISION-PC";
        readonly string Password = "REDACTED_CONFIGURE_LOCALLY";
        public void Upload(string filename)
        {
            FileInfo fileInf = new FileInfo(filename);
            string uri = host + "/" + fileInf.Name;//"ftp://" + ftpServerIP + "/" + fileInf.Name;
            FtpWebRequest reqFTP;
            // Create FtpWebRequest object from the Uri provided
            reqFTP = (FtpWebRequest)FtpWebRequest.Create(new Uri(uri/*"ftp://" + ftpServerIP + "/" + fileInf.Name*/));
            // Provide the WebPermission Credintials
            reqFTP.Credentials = new NetworkCredential(UserId, Password);
            // By default KeepAlive is true, where the control connection is not closed
            // after a command is executed.
            reqFTP.KeepAlive = false;
            // Specify the command to be executed.
            reqFTP.Method = WebRequestMethods.Ftp.UploadFile;
            // Specify the data transfer type.
            reqFTP.UseBinary = true;
            // Notify the server about the size of the uploaded file
            reqFTP.ContentLength = fileInf.Length;
            // The buffer size is set to 2kb
            int buffLength = 2048;
            byte[] buff = new byte[buffLength];
            int contentLen;
            // Opens a file stream (System.IO.FileStream) to read the file to be uploaded
            FileStream fs = fileInf.OpenRead();
            try
            {
                // Stream to which the file to be upload is written
                Stream strm = reqFTP.GetRequestStream();
                // Read from the file stream 2kb at a time
                contentLen = fs.Read(buff, 0, buffLength);
                // Till Stream content ends
                while (contentLen != 0)
                {
                    // Write Content from the file stream to the FTP Upload Stream
                    strm.Write(buff, 0, contentLen);
                    contentLen = fs.Read(buff, 0, buffLength);
                }
                // Close the file stream and the Request Stream
                strm.Close();
                fs.Close();
            }
            catch (Exception ex)
            {
                _logger.Error(ex.ToString());
                //MessageBox.Show(ex.Message, "Upload Error");
            }
        }

        public void UploadDataURLImage(string dataUrl, string filePath, string fileName)
        {
            var matchGroups = Regex.Match(dataUrl, @"^data:((?<type>[\w\/]+))?;base64,(?<data>.+)$").Groups;
            var base64Data = matchGroups["data"].Value;
            var imageData = Convert.FromBase64String(base64Data);

            using (var stream = new MemoryStream(imageData))
            {
                //FileInfo fileInf = new FileInfo(filename);
                string uri = host + "/" + filePath + "/" + fileName;//"ftp://" + ftpServerIP + "/" + fileInf.Name;
                FtpWebRequest reqFTP;
                // Create FtpWebRequest object from the Uri provided
                reqFTP = (FtpWebRequest)FtpWebRequest.Create(new Uri(uri/*"ftp://" + ftpServerIP + "/" + fileInf.Name*/));
                // Provide the WebPermission Credintials
                reqFTP.Credentials = new NetworkCredential(UserId, Password);
                // By default KeepAlive is true, where the control connection is not closed
                // after a command is executed.
                reqFTP.KeepAlive = false;
                // Specify the command to be executed.
                reqFTP.Method = WebRequestMethods.Ftp.UploadFile;
                // Specify the data transfer type.
                reqFTP.UseBinary = true;
                // Notify the server about the size of the uploaded file
                reqFTP.ContentLength = imageData.Length; // fileInf.Length;
                                                         // The buffer size is set to 2kb
                int buffLength = 2048;

                byte[] buff = new byte[buffLength];
                int contentLen;
                // Opens a file stream (System.IO.FileStream) to read the file to be uploaded
                //FileInfo fileInf = new FileInfo(imageData);
                //FileStream fs = fileInf.OpenRead();
                try
                {
                    // Stream to which the file to be upload is written
                    Stream strm = reqFTP.GetRequestStream();
                    // Read from the file stream 2kb at a time
                    contentLen = stream.Read(buff, 0, buffLength);
                    // Till Stream content ends
                    while (contentLen != 0)
                    {
                        // Write Content from the file stream to the FTP Upload Stream
                        strm.Write(buff, 0, contentLen);
                        contentLen = stream.Read(buff, 0, buffLength);
                    }
                    // Close the file stream and the Request Stream
                    strm.Close();
                    //fs.Close();
                    stream.Close();
                }
                catch (Exception ex)
                {
                    _logger.Error(ex.ToString());
                    throw;
                    //MessageBox.Show(ex.Message, "Upload Error");
                }
            }
        }

        public void UploadDataURL(string dataUrl, string filePath, string fileName)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(dataUrl);
            string uri = host + "/" + filePath + "/" + fileName;//"ftp://" + ftpServerIP + "/" + fileInf.Name;

            var stream = new MemoryStream(bytes);
            {
                //FileInfo fileInf = new FileInfo(filename);
                FtpWebRequest reqFTP;
                // Create FtpWebRequest object from the Uri provided
                reqFTP = (FtpWebRequest)FtpWebRequest.Create(new Uri(uri/*"ftp://" + ftpServerIP + "/" + fileInf.Name*/));
                // Provide the WebPermission Credintials
                reqFTP.Credentials = new NetworkCredential(UserId, Password);
                // By default KeepAlive is true, where the control connection is not closed
                // after a command is executed.
                reqFTP.KeepAlive = false;
                // Specify the command to be executed.
                reqFTP.Method = WebRequestMethods.Ftp.UploadFile;
                // Specify the data transfer type.
                reqFTP.UseBinary = true;
                // Notify the server about the size of the uploaded file
                reqFTP.ContentLength = dataUrl.Length; // fileInf.Length;
                                                       // The buffer size is set to 2kb
                int buffLength = 2048;

                byte[] buff = new byte[buffLength];
                int contentLen;

                try
                {
                    // Stream to which the file to be upload is written
                    Stream strm = reqFTP.GetRequestStream();
                    // Read from the file stream 2kb at a time
                    contentLen = stream.Read(buff, 0, buffLength);
                    // Till Stream content ends
                    while (contentLen != 0)
                    {
                        // Write Content from the file stream to the FTP Upload Stream
                        strm.Write(buff, 0, contentLen);
                        contentLen = stream.Read(buff, 0, buffLength);
                    }
                    // Close the file stream and the Request Stream
                    strm.Close();

                    stream.Close();
                }
                catch (Exception ex)
                {
                    _logger.Error(ex.ToString());
                    throw;
                    //MessageBox.Show(ex.Message, "Upload Error");
                }
            }
        }
        public void Download(string filePath, string fileName)
        {
            FtpWebRequest reqFTP;
            try
            {
                FileInfo fileInf = new FileInfo(fileName);
                string uri = host + "/" + fileInf.Name;
                //filePath = <<The full path where the file is to be created. the>>,
                //fileName = <<Name of the file to be createdNeed not name on FTP server. name name()>>
                FileStream outputStream = new FileStream(filePath + "\\" + fileName, FileMode.Create);
                reqFTP = (FtpWebRequest)FtpWebRequest.Create(uri/*new Uri("ftp://" + ftpServerIP + "/" + fileName)*/);
                reqFTP.Method = WebRequestMethods.Ftp.DownloadFile;
                reqFTP.UseBinary = true;
                reqFTP.Credentials = new NetworkCredential(UserId, Password);
                FtpWebResponse response = (FtpWebResponse)reqFTP.GetResponse();
                Stream ftpStream = response.GetResponseStream();
                long cl = response.ContentLength;
                int bufferSize = 2048;
                int readCount;
                byte[] buffer = new byte[bufferSize];
                readCount = ftpStream.Read(buffer, 0, bufferSize);
                while (readCount > 0)
                {
                    outputStream.Write(buffer, 0, readCount);
                    readCount = ftpStream.Read(buffer, 0, bufferSize);
                }
                ftpStream.Close();
                outputStream.Close();
                response.Close();
            }
            catch (Exception ex)
            {
                _logger.Error(ex.ToString());
                //MessageBox.Show(ex.Message);
                throw;
            }
        }

        public string? DownloadDataURL(string filePath, string fileName)
        {
            FtpWebRequest reqFTP;
            try
            {
                //FileInfo fileInf = new FileInfo(fileName);
                string uri = host + "/" + filePath + "/" + fileName;
                //filePath = <<The full path where the file is to be created. the>>,
                //fileName = <<Name of the file to be createdNeed not name on FTP server. name name()>>
                //FileStream outputStream = new FileStream(filePath + "\\" + fileName, FileMode.Create);
                Stream stream = new MemoryStream();
                reqFTP = (FtpWebRequest)FtpWebRequest.Create(uri);
                reqFTP.Method = WebRequestMethods.Ftp.DownloadFile;
                //reqFTP.UseBinary = true;
                reqFTP.Credentials = new NetworkCredential(UserId, Password);
                FtpWebResponse response = (FtpWebResponse)reqFTP.GetResponse();
                Stream ftpStream = response.GetResponseStream();
                long cl = response.ContentLength;
                int bufferSize = 2048;
                int readCount;
                byte[] buffer = new byte[bufferSize];
                readCount = ftpStream.Read(buffer, 0, bufferSize);
                while (readCount > 0)
                {
                    stream.Write(buffer, 0, readCount);
                    readCount = ftpStream.Read(buffer, 0, bufferSize);
                }
                string? strOut = stream.ToString();
                ftpStream.Close();
                stream.Close();
                response.Close();

                return strOut;
            }
            catch (Exception ex)
            {
                _logger.Error(ex.ToString());
                //MessageBox.Show(ex.Message);
                //return null;
                throw;
            }
        }

        public string[] GetFileList()
        {
            //string[] downloadFiles;
            StringBuilder result = new StringBuilder();
            FtpWebRequest reqFTP;
            string uri = host + "/";
            try
            {
                reqFTP = (FtpWebRequest)FtpWebRequest.Create(new Uri(uri/*"ftp://" + ftpServerIP + "/"*/));
                reqFTP.UseBinary = true;
                reqFTP.Credentials = new NetworkCredential(UserId, Password);
                reqFTP.Method = WebRequestMethods.Ftp.ListDirectory;
                WebResponse response = reqFTP.GetResponse();
                StreamReader reader = new StreamReader(response.GetResponseStream());
                string? line = reader.ReadLine();
                while (line != null)
                {
                    result.Append(line);
                    result.Append('\n');
                    line = reader.ReadLine();
                }
                // to remove the trailing '\n'
                result.Remove(result.ToString().LastIndexOf('\n'), 1);
                reader.Close();
                response.Close();
                return result.ToString().Split('\n');
            }
            catch (Exception ex)
            {
                _logger.Error(ex.ToString());
                //System.Windows.Forms.MessageBox.Show(ex.Message);
                result = new StringBuilder();
                return result.ToString().Split('\n'); ;
            }
        }
        public bool CreateFolder(string path = "/Index")
        {
            //string path = "/Index";
            bool IsCreated = true;
            try
            {
                WebRequest request = WebRequest.Create(host + path);
                request.Method = WebRequestMethods.Ftp.MakeDirectory;
                request.Credentials = new NetworkCredential(UserId, Password);
                using (var resp = (FtpWebResponse)request.GetResponse())
                {
                    Console.WriteLine(resp.StatusCode);
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex.ToString());
                IsCreated = false;
            }
            return IsCreated;
        }
        //End
    }
}
