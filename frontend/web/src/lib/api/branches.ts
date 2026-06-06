import { api, unwrapApiData } from "./client";

export type BranchListItem = {
  id: number;
  publicId: string;
  code: string;
  name: string;
  nameAr?: string | null;
  isHeadOffice: boolean;
  isActive: boolean;
  activeUserCount: number;
};

export type BranchDetail = {
  id: number;
  publicId: string;
  code: string;
  name: string;
  nameAr?: string | null;
  isHeadOffice: boolean;
  isActive: boolean;
  createdAt: string;
};

export type CreateBranchRequest = {
  code: string;
  name: string;
  nameAr?: string | null;
  isHeadOffice?: boolean;
};

export type UpdateBranchRequest = {
  name: string;
  nameAr?: string | null;
  isHeadOffice: boolean;
  isActive: boolean;
};

export const branchesApi = {
  list: () => unwrapApiData<BranchListItem[]>(api.get("/branches")),

  get: (id: number) => unwrapApiData<BranchDetail>(api.get(`/branches/${id}`)),

  create: (body: CreateBranchRequest) => unwrapApiData<BranchDetail>(api.post("/branches", body)),

  update: (id: number, body: UpdateBranchRequest) => unwrapApiData<BranchDetail>(api.put(`/branches/${id}`, body)),

  deactivate: (id: number) => unwrapApiData<void>(api.post(`/branches/${id}/deactivate`)),
};
