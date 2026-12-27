import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

export type ShopOwnerResponse = components["schemas"]["ShopOwnerResponse"];

export type CreateShopRequest = components["schemas"]["CreateShopRequest"];

export type UpdateShopRequest = components["schemas"]["UpdateShopRequest"];

export const shopApi = {
	getMyShops: async () => {
		const response =
			await axiosClient.get<ShopOwnerResponse[]>("/api/shops/me");

		return response.data;
	},

	createShop: async (request: CreateShopRequest) => {
		const response = await axiosClient.post<ShopOwnerResponse>(
			"/api/shops",
			request,
		);

		return response.data;
	},

	updateShop: async (id: string, request: UpdateShopRequest) => {
		const response = await axiosClient.put<ShopOwnerResponse>(
			`/api/shops/me/${id}`,
			request,
		);

		return response.data;
	},

	updateLogo: async (id: string, file: File) => {
		const formData = new FormData();
		formData.append("file", file);

		const response = await axiosClient.put<ShopOwnerResponse>(
			`/api/shops/me/${id}/logo`,
			formData,
		);

		return response.data;
	},

	updateBanner: async (id: string, file: File) => {
		const formData = new FormData();
		formData.append("file", file);

		const response = await axiosClient.put<ShopOwnerResponse>(
			`/api/shops/me/${id}/banner`,
			formData,
		);

		return response.data;
	},

	resubmitShop: async (id: string) => {
		await axiosClient.patch(`/api/shops/me/${id}/resubmit`);
	},
};
