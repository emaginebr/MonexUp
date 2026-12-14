using System;
using Microsoft.EntityFrameworkCore;
using Core.Domain;
using DB.Infra.Context;
using MonexUp.Domain.Impl.Core;
using MonexUp.Domain.Interfaces.Core;

namespace DB.Infra
{
    public class UnitOfWork : IUnitOfWork
    {

        private readonly MonexUpContext _ccsContext;
        private readonly ILogCore _log;

        public UnitOfWork(ILogCore log, MonexUpContext ccsContext)
        {
            this._ccsContext = ccsContext;
            _log = log;
        }

        public void ExecuteInTransaction(Action action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            var strategy = _ccsContext.Database.CreateExecutionStrategy();
            strategy.Execute(() =>
            {
                using var transaction = _ccsContext.Database.BeginTransaction();
                try
                {
                    action();
                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            });
        }

        public ITransaction BeginTransaction()
        {
            try
            {
                _log.Log("Iniciando bloco de transação.", Levels.Trace);
                return new TransactionDisposable(_log, _ccsContext.Database.BeginTransaction());
            }
            catch(Exception e)
            {
                throw e;
            }
        }
    }
}
