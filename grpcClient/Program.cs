using System.Threading.Tasks;
using Google.Protobuf;
using Grpc.Net.Client;
using grpcFileTransportClient;

namespace grpcCient
{
    class Program
    {
        static async Task Main(string[] args)
        {
            using var channel = GrpcChannel.ForAddress("http://localhost:5287");
            var Client = new FileService.FileServiceClient(channel);

            string file = @"C:\Users\Cagat\Videos\Dota 2\Dota 2 2024.10.07 - 22.58.50.01.mp4";

            using FileStream fileStream = new FileStream(file, FileMode.Open);
            var content = new BytesContent
            {
                FileSize = fileStream.Length,
                ReadedByte = 0,
                Info = new grpcFileTransportClient.FileInfo{FileName = Path.GetFileNameWithoutExtension(fileStream.Name), FileExtension = Path.GetExtension(fileStream.Name) }
            };

            var upload = Client.FileUpload();
            byte[] buffer = new byte[2048];
            while ((content.ReadedByte = await fileStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
            {
                content.Buffer = ByteString.CopyFrom(buffer, 0, (int)content.ReadedByte);
                await upload.RequestStream.WriteAsync(content);
            }

            await upload.RequestStream.CompleteAsync();
            await upload.ResponseAsync;
            fileStream.Close();
        }
    }
}