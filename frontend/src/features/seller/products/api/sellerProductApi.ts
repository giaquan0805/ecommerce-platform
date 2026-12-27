import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

export type SellerProductDetailResponse =
	components["schemas"]["SellerProductDetailResponse"];

export type SellerProductListResponse =
	components["schemas"]["SellerProductListResponse"];

export type CreateProductRequest =
	components["schemas"]["CreateProductRequest"];

export type UpdateProductRequest =
	components["schemas"]["UpdateProductRequest"];

export type CategoryResponse = components["schemas"]["CategoryResponse"];

type PagedProducts =
	components["schemas"]["PagedResultOfSellerProductListResponse"];

interface SellerProductQuery {
	Page: number;
	PageSize: number;
	Search?: string;
	Status?: number;
}

export const sellerProductApi = {
	getProducts: async (shopId: string, params: SellerProductQuery) => {
		const response = await axiosClient.get<PagedProducts>(
			`/api/seller/shops/${shopId}/products`,
			{ params },
		);

		return response.data;
	},

	getProductById: async (shopId: string, id: string) => {
		const response = await axiosClient.get<SellerProductDetailResponse>(
			`/api/seller/shops/${shopId}/products/${id}`,
		);

		return response.data;
	},

	createProduct: async (shopId: string, request: CreateProductRequest) => {
		const response = await axiosClient.post<SellerProductDetailResponse>(
			`/api/seller/shops/${shopId}/products`,
			request,
		);

		return response.data;
	},

	updateProduct: async (
		shopId: string,
		id: string,
		request: UpdateProductRequest,
	) => {
		const response = await axiosClient.put<SellerProductDetailResponse>(
			`/api/seller/shops/${shopId}/products/${id}`,
			request,
		);

		return response.data;
	},

	getCategories: async () => {
		const response =
			await axiosClient.get<CategoryResponse[]>("/api/Categories");

		return response.data;
	},

	publishProduct: async (shopId: string, id: string) => {
		await axiosClient.patch(
			`/api/seller/shops/${shopId}/products/${id}/publish`,
		);
	},

	unpublishProduct: async (shopId: string, id: string) => {
		await axiosClient.patch(
			`/api/seller/shops/${shopId}/products/${id}/unpublish`,
		);
	},

	archiveProduct: async (shopId: string, id: string) => {
		await axiosClient.patch(
			`/api/seller/shops/${shopId}/products/${id}/archive`,
		);
	},

	enableTryOn: async (shopId: string, id: string) => {
		await axiosClient.patch(
			`/api/seller/shops/${shopId}/products/${id}/try-on/enable`,
		);
	},

	disableTryOn: async (shopId: string, id: string) => {
		await axiosClient.patch(
			`/api/seller/shops/${shopId}/products/${id}/try-on/disable`,
		);
	},
};
