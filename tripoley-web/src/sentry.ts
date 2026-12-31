import * as Sentry from "@sentry/react";

const dsn = import.meta.env.VITE_SENTRY_DSN as string | undefined;

if (dsn) {
  const redactAccessToken = (value: string): string =>
    value.replace(/access_token=[^&]*/gi, "access_token=[Filtered]");

  Sentry.init({
    dsn,
    environment: import.meta.env.MODE,
    release: (import.meta.env.VITE_APP_VERSION as string | undefined) ?? "dev",
    tracesSampleRate: 0,
    beforeBreadcrumb(breadcrumb) {
      if (typeof breadcrumb.data?.url === "string") {
        breadcrumb.data.url = redactAccessToken(breadcrumb.data.url);
      }
      if (typeof breadcrumb.message === "string") {
        breadcrumb.message = redactAccessToken(breadcrumb.message);
      }
      return breadcrumb;
    },
    beforeSend(event) {
      if (event.request?.url) {
        event.request.url = redactAccessToken(event.request.url);
      }
      for (const value of event.exception?.values ?? []) {
        if (value.value) {
          value.value = redactAccessToken(value.value);
        }
      }
      return event;
    },
  });
}
