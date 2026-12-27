import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

export type SellerProductImageResponse =
	components["schemas"]["SellerProductImageResponse"];

export type UpdateProductImageRequest =
	components["schemas"]["UpdateProductImageRequest"];

interface UploadProductImageRequest {
	file: File;
	imageType: number;
	color?: string;
	isPrimary: boolean;
	sortOrder: number;
	altText?: string;
}

const getBaseUrl = (shopId: string, productId: string) =>
	`/api/seller/shops/${shopId}/products/${productId}/images`;

export const sellerImageApi = {
	getImages: async (shopId: string, productId: string) => {
		const response = await axiosClient.get<SellerProductImageResponse[]>(
			getBaseUrl(shopId, productId),
		);

		return response.data;
	},

	uploadImage: async (
		shopId: string,
		productId: string,
		request: UploadProductImageRequest,
	) => {
		const formData = new FormData();

		formData.append("File", request.file);
		formData.append("ImageType", String(request.imageType));
		formData.append("IsPrimary", String(request.isPrimary));
		formData.append("SortOrder", String(request.sortOrder));

		if (request.color) {
			formData.append("Color", request.color);
		}

		if (request.altText) {
			formData.append("AltText", request.altText);
		}

		const response = await axiosClient.post<SellerProductImageResponse>(
			getBaseUrl(shopId, productId),
			formData,
			{
				headers: {
					"Content-Type": "multipart/form-data",
				},
				timeout: 120000,
			},
		);

		return response.data;
	},

	updateImage: async (
		shopId: string,
		productId: string,
		id: string,
		request: UpdateProductImageRequest,
	) => {
		const response = await axiosClient.put<SellerProductImageResponse>(
			`${getBaseUrl(shopId, productId)}/${id}`,
			request,
		);

		return response.data;
	},

	setPrimaryImage: async (shopId: string, productId: string, id: string) => {
		await axiosClient.patch(`${getBaseUrl(shopId, productId)}/${id}/primary`);
	},

	deleteImage: async (shopId: string, productId: string, id: string) => {
		await axiosClient.delete(`${getBaseUrl(shopId, productId)}/${id}`);
	},
};
