using System.Threading.Tasks;
using Grpc.Net.Client;
using grpcFileTransportDownloadClient;

namespace grpcDownloadClient
{
    class Program
    {
        static async Task Main(string[] args)
        {
            using var channel = GrpcChannel.ForAddress("http://localhost:5287");
            var client = new FileService.FileServiceClient(channel);

            string downloadPath = @"C:\Users\Cagat\Desktop\gRPCFileStreaming\grpcDownloadClient\DownloadedFiles";
            if (!Directory.Exists(downloadPath))
                Directory.CreateDirectory(downloadPath);

            var fileInfo = new grpcFileTransportDownloadClient.FileInfo
            {
                FileExtension = ".mp4",
                FileName = "Dota 2 2024.10.07 - 22.58.50.01",
            };

            FileStream? fileStream = null;

            var request = client.FileDownload(fileInfo);

            CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
            int count = 0;
            decimal chunkSize = 0;
            while (await request.ResponseStream.MoveNext(cancellationTokenSource.Token))
            {
                if (count++ == 0)
                {
                    fileStream = new FileStream(
                        @$"{downloadPath}\{request.ResponseStream.Current.Info.FileName}{request.ResponseStream.Current.Info.FileExtension}",
                        FileMode.CreateNew
                    );
                    fileStream.SetLength(request.ResponseStream.Current.FileSize);
                }

                var buffer = request.ResponseStream.Current.Buffer.ToByteArray();
                await fileStream!.WriteAsync(buffer, 0, (int)request.ResponseStream.Current.ReadedByte);

                System.Console.WriteLine($"{Math.Round((chunkSize += request.ResponseStream.Current.ReadedByte) * 100) / request.ResponseStream.Current.FileSize}%");
            }
            System.Console.WriteLine("Yüklendi");
            if (fileStream != null)
            {
                await fileStream.DisposeAsync();
                fileStream.Close();
            }
        }
    }
}