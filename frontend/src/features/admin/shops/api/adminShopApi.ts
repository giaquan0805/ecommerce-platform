import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

type AdminShopResponse = components["schemas"]["AdminShopResponse"];

type PagedShopResponse =
	components["schemas"]["PagedResultOfAdminShopResponse"];

type RejectShopRequest = components["schemas"]["RejectShopRequest"];

interface ShopQuery {
	Page: number;
	PageSize: number;
	Search?: string;
	Status?: number;
}

export const adminShopApi = {
	getShops: async (params: ShopQuery) => {
		const response = await axiosClient.get<PagedShopResponse>(
			"/api/admin/shops",
			{ params },
		);

		return response.data;
	},

	getShopById: async (id: string) => {
		const response = await axiosClient.get<AdminShopResponse>(
			`/api/admin/shops/${id}`,
		);

		return response.data;
	},

	approveShop: async (id: string) => {
		await axiosClient.patch(`/api/admin/shops/${id}/approve`);
	},

	rejectShop: async (id: string, request: RejectShopRequest) => {
		await axiosClient.patch(`/api/admin/shops/${id}/reject`, request);
	},

	suspendShop: async (id: string) => {
		await axiosClient.patch(`/api/admin/shops/${id}/suspend`);
	},

	restoreShop: async (id: string) => {
		await axiosClient.patch(`/api/admin/shops/${id}/restore`);
	},
};
