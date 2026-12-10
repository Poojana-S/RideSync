using RideSync.Dao;

namespace RideSync.Service
{
    public class RideSyncServiceImpl : IRideSyncService
    {
        private readonly IRideSyncDao _dao;
        public RideSyncServiceImpl()
        {
            _dao = new RideSyncDaoImpl();
        }
    }
}
