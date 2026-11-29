using FaroALaDeriva.Lighthouse;

namespace FaroALaDeriva.UI
{
    // Textos de los avisos de navegación (F4-03), desde UiTexts.
    public static class NavigationMessages
    {
        // Respuesta del host a una orden del timonel (solo a él). Devuelve false si no merece aviso en la pila de la
        // HUD (el aviso para todos ya lo cuenta): igualmente se escribe en la carta.
        public static string Local(UiTexts texts, NavNotice notice, LighthouseNavigation navigation, out NoticeKind kind,
                                   out bool pushToHud)
        {
            var name = navigation != null ? navigation.DestinationName(notice.Destination) : notice.Destination.ToString();
            pushToHud = true;
            switch (notice.Result)
            {
                case NavCommandResult.CourseSet:
                    kind = NoticeKind.Good;
                    pushToHud = false;
                    return UiTexts.Format(texts.navCourseSetFormat, name);
                case NavCommandResult.Queued:
                    kind = NoticeKind.Neutral;
                    pushToHud = false;
                    return UiTexts.Format(texts.navQueuedFormat, name);
                case NavCommandResult.Halted:
                    kind = NoticeKind.Neutral;
                    pushToHud = false;
                    return texts.navHalted;
                case NavCommandResult.AlreadyThere:
                    kind = NoticeKind.Neutral;
                    return UiTexts.Format(texts.navAlreadyThereFormat, name);
                case NavCommandResult.Blocked:
                    kind = NoticeKind.Bad;
                    return UiTexts.Format(texts.navBlockedFormat, name);
                case NavCommandResult.NotDaytime:
                    kind = NoticeKind.Bad;
                    return texts.navNotDaytime;
                case NavCommandResult.HelmBusy:
                    kind = NoticeKind.Bad;
                    return texts.navHelmBusy;
                case NavCommandResult.NotAtHelm:
                    kind = NoticeKind.Bad;
                    return texts.navNotAtHelm;
                case NavCommandResult.NotMoving:
                    kind = NoticeKind.Neutral;
                    return texts.navNotMoving;
                case NavCommandResult.None:
                    kind = NoticeKind.Neutral;
                    pushToHud = false;
                    return string.Empty;
                default:
                    kind = NoticeKind.Bad;
                    return texts.navNotReady;
            }
        }

        // Cambio de rumbo visto por todos (OnCourseChanged). Vacío si no hay nada que anunciar.
        public static string Course(UiTexts texts, LighthouseNavigation navigation, out NoticeKind kind)
        {
            kind = NoticeKind.Neutral;
            if (navigation == null || !navigation.IsReady)
            {
                return string.Empty;
            }
            switch (navigation.Status)
            {
                case NavCourseStatus.Sailing:
                    if (navigation.Halting)
                    {
                        if (navigation.PendingDestination != LighthouseNavigation.NoDestination)
                        {
                            return UiTexts.Format(texts.navQueuedFormat, navigation.DestinationName(navigation.PendingDestination));
                        }
                        return navigation.CanSailNow() ? texts.navHaltAll : texts.navDuskHalt;
                    }
                    kind = NoticeKind.Good;
                    return UiTexts.Format(texts.navDepartFormat, navigation.DestinationName(navigation.Destination));
                case NavCourseStatus.Arrived:
                    kind = NoticeKind.Good;
                    return UiTexts.Format(texts.navArriveFormat, navigation.DestinationName(navigation.Destination));
                default:
                    return string.Empty; // Halted: ya se avisó al echar el ancla; Idle: colocado (carga / depuración)
            }
        }
    }
}
