import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

export type OrderDetailResponse = components["schemas"]["OrderDetailResponse"];

type PagedOrders = components["schemas"]["PagedResultOfOrderListResponse"];

type CancelOrderRequest = components["schemas"]["CancelOrderRequest"];

interface SellerOrderQuery {
	Page: number;
	PageSize: number;
	Status?: number;
}

const getBaseUrl = (shopId: string) => `/api/seller/shops/${shopId}/orders`;

export const sellerOrderApi = {
	getOrders: async (shopId: string, params: SellerOrderQuery) => {
		const response = await axiosClient.get<PagedOrders>(getBaseUrl(shopId), {
			params,
		});

		return response.data;
	},

	getOrderById: async (shopId: string, id: string) => {
		const response = await axiosClient.get<OrderDetailResponse>(
			`${getBaseUrl(shopId)}/${id}`,
		);

		return response.data;
	},

	confirmOrder: async (shopId: string, id: string) => {
		await axiosClient.patch(`${getBaseUrl(shopId)}/${id}/confirm`);
	},

	shipOrder: async (shopId: string, id: string) => {
		await axiosClient.patch(`${getBaseUrl(shopId)}/${id}/ship`);
	},

	deliverOrder: async (shopId: string, id: string) => {
		await axiosClient.patch(`${getBaseUrl(shopId)}/${id}/deliver`);
	},

	cancelOrder: async (
		shopId: string,
		id: string,
		request: CancelOrderRequest,
	) => {
		await axiosClient.patch(`${getBaseUrl(shopId)}/${id}/cancel`, request);
	},
};
