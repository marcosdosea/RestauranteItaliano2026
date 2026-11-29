
using Core;
using Core.Datatables;
using Core.Service;
using Microsoft.EntityFrameworkCore;

namespace Service
{
    public class FuncionarioService : IFuncionarioService
    {
        private readonly RestauranteContext context;

        public FuncionarioService(RestauranteContext context)
        {
            this.context = context;
        }

        /// <summary>
        /// Cria um novo funcionário, caso o restaurante e o tipo existam.
        /// </summary>
        public uint Create(Funcionario funcionario)
        {
            if (funcionario == null)
                throw new ServiceException(
                    "Os dados do funcionário não foram informados.");

            ValidarReferencias(funcionario);

            context.Funcionarios.Add(funcionario);
            context.SaveChanges();

            return funcionario.Id;
        }

        /// <summary>
        /// Exclui um funcionário, caso exista e não esteja associado a pedidos.
        /// </summary>
        public void Delete(uint id)
        {
            if (id == 0)
                throw new ServiceException(
                    "Identificador de funcionário inválido.");

            var funcionario = context.Funcionarios
                .FirstOrDefault(f => f.Id == id);

            if (funcionario == null)
                throw new ServiceException("Funcionário não encontrado.");

            var possuiPedidos = context.Pedidos
                .Any(p => p.IdGarcom == funcionario.Id);

            if (possuiPedidos)
                throw new ServiceException(
                    "Não é possível excluir o funcionário porque ele está associado a pedidos.");

            context.Funcionarios.Remove(funcionario);
            context.SaveChanges();
        }

        /// <summary>
        /// Atualiza um funcionário existente.
        /// </summary>
        public void Edit(Funcionario funcionario)
        {
            if (funcionario == null)
                throw new ServiceException(
                    "Os dados do funcionário não foram informados.");

            var funcionarioExiste = context.Funcionarios
                .Any(f => f.Id == funcionario.Id);

            if (!funcionarioExiste)
                throw new ServiceException("Funcionário não encontrado.");

            ValidarReferencias(funcionario);

            context.Funcionarios.Update(funcionario);
            context.SaveChanges();
        }

        /// <summary>
        /// Obtém um funcionário pelo ID.
        /// </summary>
        public Funcionario? Get(uint id)
        {
            return context.Funcionarios
                .Include(f => f.IdTipoFuncionarioNavigation)
                .Include(f => f.IdRestauranteNavigation)
                .AsNoTracking()
                .FirstOrDefault(f => f.Id == id);
        }

        /// <summary>
        /// Recupera todos os funcionários.
        /// </summary>
        public IEnumerable<Funcionario> GetAll()
        {
            return context.Funcionarios
                .Include(f => f.IdRestauranteNavigation)
                .Include(f => f.IdTipoFuncionarioNavigation)
                .AsNoTracking()
                .OrderBy(f => f.Nome);
        }

        /// <summary>
        /// Obtém funcionários pelo nome.
        /// </summary>
        public IEnumerable<Funcionario> GetByNome(string nome)
        {
            var funcionarios = context.Funcionarios
                .AsNoTracking();

            if (string.IsNullOrWhiteSpace(nome))
                return funcionarios.OrderBy(f => f.Nome);

            var termo = nome.Trim();

            return funcionarios
                .Where(f => f.Nome.Contains(termo))
                .OrderBy(f => f.Nome);
        }

        /// <summary>
        /// Busca os garçons de um restaurante específico.
        /// </summary>
        public IEnumerable<Funcionario> GetGarconsPorRestaurante(
            uint idRestaurante)
        {
            return context.Funcionarios
                .Include(f => f.IdTipoFuncionarioNavigation)
                .AsNoTracking()
                .Where(f =>
                    f.IdRestaurante == idRestaurante &&
                    f.IdTipoFuncionarioNavigation.Nome == "Garçom")
                .OrderBy(f => f.Nome);
        }

        /// <summary>
        /// Valida se o restaurante e o tipo de funcionário existem.
        /// </summary>
        private void ValidarReferencias(Funcionario funcionario)
        {
            var restauranteExiste = context.Restaurantes
                .Any(r => r.Id == funcionario.IdRestaurante);

            if (!restauranteExiste)
                throw new ServiceException("Restaurante não encontrado.");

            var tipoExiste = context.Tipofuncionarios
                .Any(t => t.Id == funcionario.IdTipoFuncionario);

            if (!tipoExiste)
                throw new ServiceException(
                    "Tipo de funcionário não encontrado.");
        }

        /// <summary>
        /// Recupera os funcionários de forma paginada para o DataTables.
        /// </summary>
        public DatatableResponse<Funcionario> GetDataPage(
            DatatableRequest request)
        {
            var funcionarios = context.Funcionarios
                .Include(f => f.IdTipoFuncionarioNavigation)
                .Include(f => f.IdRestauranteNavigation)
                .AsNoTracking();

            var totalRecords = funcionarios.Count();

            // Pesquisa
            if (request.Search != null &&
                !string.IsNullOrWhiteSpace(
                    request.Search.GetValueOrDefault("value")))
            {
                var searchValue =
                    request.Search.GetValueOrDefault("value")
                    ?? string.Empty;

                funcionarios = funcionarios.Where(f =>
                    f.Id.ToString().Contains(searchValue) ||
                    f.Nome.ToLower().Contains(searchValue.ToLower()) ||
                    f.Cpf.Contains(searchValue) ||
                    f.IdTipoFuncionarioNavigation.Nome.ToLower()
                        .Contains(searchValue.ToLower()) ||
                    f.IdRestauranteNavigation.Nome.ToLower()
                        .Contains(searchValue.ToLower()));
            }

            // Ordenação
            if (request.Order != null && request.Order.Count > 0)
            {
                string coluna =
                    request.Order[0].GetValueOrDefault("column") ?? "0";

                string direcao =
                    request.Order[0].GetValueOrDefault("dir") ?? "asc";

                switch (coluna)
                {
                    case "0":
                        funcionarios = direcao == "asc"
                            ? funcionarios.OrderBy(f => f.Id)
                            : funcionarios.OrderByDescending(f => f.Id);
                        break;

                    case "1":
                        funcionarios = direcao == "asc"
                            ? funcionarios.OrderBy(f => f.Nome)
                            : funcionarios.OrderByDescending(f => f.Nome);
                        break;

                    case "2":
                        funcionarios = direcao == "asc"
                            ? funcionarios.OrderBy(f => f.Cpf)
                            : funcionarios.OrderByDescending(f => f.Cpf);
                        break;

                    case "3":
                        funcionarios = direcao == "asc"
                            ? funcionarios.OrderBy(f => f.IdTipoFuncionarioNavigation.Nome)
                            : funcionarios.OrderByDescending(f => f.IdTipoFuncionarioNavigation.Nome);
                        break;

                    case "4":
                        funcionarios = direcao == "asc"
                            ? funcionarios.OrderBy(f => f.IdRestauranteNavigation.Nome)
                            : funcionarios.OrderByDescending(f => f.IdRestauranteNavigation.Nome);
                        break;
                }
            }

            var countRecordsFiltered = funcionarios.Count();

            // Paginação
            funcionarios = funcionarios
                .Skip(request.Start)
                .Take(request.Length);

            return new DatatableResponse<Funcionario>()
            {
                Data = funcionarios.ToList(),
                Draw = request.Draw,
                RecordsFiltered = countRecordsFiltered,
                RecordsTotal = totalRecords
            };
        }
    }
}
