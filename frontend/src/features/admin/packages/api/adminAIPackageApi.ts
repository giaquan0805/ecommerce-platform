import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

type AdminAIPackageResponse = components["schemas"]["AdminAIPackageResponse"];

type PagedPackageResponse =
	components["schemas"]["PagedResultOfAdminAIPackageResponse"];

type CreateAIPackageRequest = components["schemas"]["CreateAIPackageRequest"];

type UpdateAIPackageRequest = components["schemas"]["UpdateAIPackageRequest"];

interface PackageQuery {
	Page: number;
	PageSize: number;
	Search?: string;
	IsActive?: boolean;
}

export const adminAIPackageApi = {
	getPackages: async (params: PackageQuery) => {
		const response = await axiosClient.get<PagedPackageResponse>(
			"/api/admin/ai/packages",
			{ params },
		);

		return response.data;
	},

	getPackageById: async (id: string) => {
		const response = await axiosClient.get<AdminAIPackageResponse>(
			`/api/admin/ai/packages/${id}`,
		);

		return response.data;
	},

	createPackage: async (request: CreateAIPackageRequest) => {
		const response = await axiosClient.post<AdminAIPackageResponse>(
			"/api/admin/ai/packages",
			request,
		);

		return response.data;
	},

	updatePackage: async (id: string, request: UpdateAIPackageRequest) => {
		const response = await axiosClient.put<AdminAIPackageResponse>(
			`/api/admin/ai/packages/${id}`,
			request,
		);

		return response.data;
	},

	activatePackage: async (id: string) => {
		await axiosClient.patch(`/api/admin/ai/packages/${id}/activate`);
	},

	deactivatePackage: async (id: string) => {
		await axiosClient.patch(`/api/admin/ai/packages/${id}/deactivate`);
	},
};
