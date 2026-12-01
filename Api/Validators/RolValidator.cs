using Api.Dtos;
using FluentValidation;

namespace Api.Validators;

public class RegistrarRolValidator : AbstractValidator<RegistrarRequestRolDto>
{
    public RegistrarRolValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre del rol es obligatorio.")
            .MaximumLength(30).WithMessage("El nombre del rol no puede exceder los 30 caracteres.");

        RuleFor(x => x.Permisos)
            .NotNull().WithMessage("La lista de permisos es obligatoria.");
    }
}

public class EditarRolValidator : AbstractValidator<EditarRequestRolDto>
{
    public EditarRolValidator()
    {
        RuleFor(x => x.IdRol)
            .NotEmpty().WithMessage("El ID del rol es obligatorio.");

        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre del rol es obligatorio.")
            .MaximumLength(30).WithMessage("El nombre del rol no puede exceder los 30 caracteres.");

        RuleFor(x => x.Permisos)
            .NotNull().WithMessage("La lista de permisos es obligatoria.");
    }
}
