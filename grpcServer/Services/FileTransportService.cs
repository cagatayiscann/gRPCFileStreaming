using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using grpcFileTransportServer;
using Microsoft.AspNetCore.Routing.Constraints;

namespace grpcServer.Services
{
    public class FileTransportService : FileService.FileServiceBase
    {

        readonly IWebHostEnvironment _webHostEnvironment;
        public FileTransportService(IWebHostEnvironment webHostEnvironment)
        {
            _webHostEnvironment = webHostEnvironment;
        }

        public override async Task<Empty> FileUpload(IAsyncStreamReader<BytesContent> requestStream, ServerCallContext context)
        {
            //Streamın yapılacağı dizini belirleyelim
            string path = Path.Combine(_webHostEnvironment.WebRootPath, "files");
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);

            FileStream? fileStream = null;
            int count = 0;
            decimal chunkSize = 0;
            try
            {
                while (await requestStream.MoveNext())
                {
                    if (count++ == 0)
                    {
                        fileStream = new FileStream(
                            $"{path}/{requestStream.Current.Info.FileName}{requestStream.Current.Info.FileExtension}",
                            FileMode.CreateNew
                        );
                        fileStream.SetLength(requestStream.Current.FileSize);
                    }

                    var buffer = requestStream.Current.Buffer.ToByteArray();
                    var bytesToWrite = (int)requestStream.Current.ReadedByte;

                    await fileStream!.WriteAsync(buffer, 0, bytesToWrite);

                    System.Console.WriteLine($"{Math.Round((chunkSize += requestStream.Current.ReadedByte) * 100) / requestStream.Current.FileSize}%");
                }
            }
            finally
            {
                if (fileStream != null)
                {
                    await fileStream.DisposeAsync();
                    fileStream.Close();
                }
            }

            return new Empty();
        }

        public override async Task FileDownload(grpcFileTransportServer.FileInfo request, IServerStreamWriter<BytesContent> responseStream, ServerCallContext context)
        {
            string path = Path.Combine(_webHostEnvironment.WebRootPath, "files");

            using FileStream fileStream = new FileStream(
                Path.Combine(path, $"{request.FileName}{request.FileExtension}"),
                FileMode.Open,
                FileAccess.Read
            );

            byte[] buffer = new byte[2048];

            BytesContent content = new BytesContent
            {
                FileSize = fileStream.Length,
                Info = new grpcFileTransportServer.FileInfo { FileName = Path.GetFileNameWithoutExtension(fileStream.Name), FileExtension = Path.GetExtension(fileStream.Name) },
                ReadedByte = 0
            };

            while ((content.ReadedByte = await fileStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
            {
                content.Buffer = ByteString.CopyFrom(buffer, 0, (int)content.ReadedByte);
                await responseStream.WriteAsync(content);
            }
            fileStream.Close();
        }

    }
}