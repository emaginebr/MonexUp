using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Core.Domain
{
    public interface IUnitOfWork
    {
        ITransaction BeginTransaction();

        /// <summary>
        /// Executa o bloco numa transação (commit se terminar, rollback se lançar). Compatível com a estratégia de
        /// retry do EF: o bloco pode ser reexecutado inteiro, então não deve ter efeito fora do banco.
        /// </summary>
        void ExecuteInTransaction(Action action);
    }
    public interface ITransaction : IDisposable
    {
        void Commit();
        void Rollback();
    }
}
