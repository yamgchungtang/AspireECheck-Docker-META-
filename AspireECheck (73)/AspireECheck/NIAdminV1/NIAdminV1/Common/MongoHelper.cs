using MongoDB.Driver;

namespace NIAdminV1.Common
{
    public class UserProfile
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();

        public string UserName { get; set; }

        public string Email { get; set; }
    }

    public interface IUserRepository
    {
        Task<List<UserProfile>> GetAllAsync();
        Task AddAsync(UserProfile user);
    }
    public class MongoUserRepository : IUserRepository
    {
        private readonly IMongoCollection<UserProfile> _collection;

        public MongoUserRepository(IMongoClient mongoClient)
        {
            var database = mongoClient.GetDatabase("NIAdminV1Db");
            _collection = database.GetCollection<UserProfile>("Users");
        }

        public async Task<List<UserProfile>> GetAllAsync()
        {
            return await _collection.Find(_ => true).ToListAsync();
        }

        public async Task AddAsync(UserProfile user)
        {
            await _collection.InsertOneAsync(user);
        }
    }


}
