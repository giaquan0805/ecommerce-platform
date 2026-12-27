import axiosClient from "../../../shared/api/axiosClient";
import type { components } from "../../../shared/api/schema";

export type CartResponse = components["schemas"]["CartResponse"];

export type CartItemResponse = components["schemas"]["CartItemResponse"];

export type AddCartItemRequest = components["schemas"]["AddCartItemRequest"];

export type UpdateCartItemRequest =
	components["schemas"]["UpdateCartItemRequest"];

export const getCart = async () => {
	const response = await axiosClient.get<CartResponse>("/api/cart");

	return response.data;
};

export const addCartItem = async (request: AddCartItemRequest) => {
	const response = await axiosClient.post<CartResponse>(
		"/api/cart/items",
		request,
	);

	return response.data;
};

export const updateCartItem = async (
	id: number | string,
	request: UpdateCartItemRequest,
) => {
	const response = await axiosClient.put<CartResponse>(
		`/api/cart/items/${id}`,
		request,
	);

	return response.data;
};

export const removeCartItem = async (id: number | string) => {
	await axiosClient.delete(`/api/cart/items/${id}`);
};

export const clearCart = async () => {
	await axiosClient.delete("/api/cart");
};

export type BulkAddCartItemsRequest =
	components["schemas"]["BulkAddCartItemsRequest"];

export const bulkAddCartItems = async (request: BulkAddCartItemsRequest) => {
	const response = await axiosClient.post<CartResponse>(
		"/api/cart/items/bulk",
		request,
	);

	return response.data;
};
