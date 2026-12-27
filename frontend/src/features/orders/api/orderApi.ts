import axiosClient from "../../../shared/api/axiosClient";
import type { components } from "../../../shared/api/schema";

export type OrderListResponse = components["schemas"]["OrderListResponse"];

export type OrderDetailResponse = components["schemas"]["OrderDetailResponse"];

export type PagedOrderResponse =
	components["schemas"]["PagedResultOfOrderListResponse"];

export type CancelOrderRequest = components["schemas"]["CancelOrderRequest"];

export const getOrders = async (page = 1) => {
	const response = await axiosClient.get<PagedOrderResponse>("/api/orders", {
		params: {
			Page: page,
			PageSize: 10,
		},
	});

	return response.data;
};

export const getOrderById = async (id: number | string) => {
	const response = await axiosClient.get<OrderDetailResponse>(
		`/api/orders/${id}`,
	);

	return response.data;
};

export const cancelOrder = async (
	id: number | string,
	request: CancelOrderRequest,
) => {
	await axiosClient.patch(`/api/orders/${id}/cancel`, request);
};

export const completeOrder = async (id: number | string) => {
	await axiosClient.patch(`/api/orders/${id}/complete`);
};
