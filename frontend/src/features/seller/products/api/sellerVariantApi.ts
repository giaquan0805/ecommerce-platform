import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

export type SellerProductVariantResponse =
	components["schemas"]["SellerProductVariantResponse"];

export type CreateProductVariantRequest =
	components["schemas"]["CreateProductVariantRequest"];

export type UpdateProductVariantRequest =
	components["schemas"]["UpdateProductVariantRequest"];

export type UpdateVariantStockRequest =
	components["schemas"]["UpdateVariantStockRequest"];

const getBaseUrl = (shopId: string, productId: string) =>
	`/api/seller/shops/${shopId}/products/${productId}/variants`;

export const sellerVariantApi = {
	getVariants: async (shopId: string, productId: string) => {
		const response = await axiosClient.get<SellerProductVariantResponse[]>(
			getBaseUrl(shopId, productId),
		);

		return response.data;
	},

	createVariant: async (
		shopId: string,
		productId: string,
		request: CreateProductVariantRequest,
	) => {
		const response = await axiosClient.post<SellerProductVariantResponse>(
			getBaseUrl(shopId, productId),
			request,
		);

		return response.data;
	},

	updatePrice: async (
		shopId: string,
		productId: string,
		id: string,
		request: UpdateProductVariantRequest,
	) => {
		const response = await axiosClient.put<SellerProductVariantResponse>(
			`${getBaseUrl(shopId, productId)}/${id}`,
			request,
		);

		return response.data;
	},

	updateStock: async (
		shopId: string,
		productId: string,
		id: string,
		request: UpdateVariantStockRequest,
	) => {
		const response = await axiosClient.patch<SellerProductVariantResponse>(
			`${getBaseUrl(shopId, productId)}/${id}/stock`,
			request,
		);

		return response.data;
	},

	activateVariant: async (shopId: string, productId: string, id: string) => {
		await axiosClient.patch(`${getBaseUrl(shopId, productId)}/${id}/activate`);
	},

	deactivateVariant: async (shopId: string, productId: string, id: string) => {
		await axiosClient.patch(
			`${getBaseUrl(shopId, productId)}/${id}/deactivate`,
		);
	},
};
