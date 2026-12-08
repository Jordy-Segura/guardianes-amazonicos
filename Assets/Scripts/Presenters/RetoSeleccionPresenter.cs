namespace GuardianesAmazonicos.Presenters
{
    /// <summary>
    /// Presenter estándar para actividades de selección construidas con la plantilla base.
    /// Hereda todo el ciclo MVP de <see cref="PresenterRetoBase"/> y habilita soporte de bienvenida.
    /// </summary>
    public sealed class RetoSeleccionPresenter : PresenterRetoBase
    {
        protected override bool PermitirBienvenida => true;
    }
}
