import { serviceCenterLabels } from "@/lib/labels/service-center";

export const siteConfig = {
  name: "ASMP",
  nameAr: serviceCenterLabels.systemNameAr,
  description: serviceCenterLabels.systemDescription,
  version: "0.1.0",
  locale: "ar-SA",
  direction: "rtl" as const,
  apiVersion: "v1",
} as const;
