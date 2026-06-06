import { toast as sonner } from "sonner";

type ToastOptions = {
  description?: string;
  duration?: number;
};

export const toast = {
  success(message: string, options?: ToastOptions) {
    return sonner.success(message, options);
  },
  error(message: string, options?: ToastOptions) {
    return sonner.error(message, options);
  },
  info(message: string, options?: ToastOptions) {
    return sonner.info(message, options);
  },
  warning(message: string, options?: ToastOptions) {
    return sonner.warning(message, options);
  },
  promise<T>(
    promise: Promise<T>,
    messages: { loading: string; success: string; error: string },
  ) {
    return sonner.promise(promise, messages);
  },
  dismiss(id?: string | number) {
    sonner.dismiss(id);
  },
};
