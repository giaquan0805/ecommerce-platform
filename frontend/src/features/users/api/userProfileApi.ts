import axiosClient from "../../../shared/api/axiosClient";
import type { components } from "../../../shared/api/schema";

type UserProfileResponse = components["schemas"]["UserProfileResponse"];

type UpdateProfileRequest = components["schemas"]["UpdateProfileRequest"];

type ChangePasswordRequest = components["schemas"]["ChangePasswordRequest"];

type AvatarResponse = components["schemas"]["AvatarResponse"];

export const userProfileApi = {
	getProfile: async () => {
		const response =
			await axiosClient.get<UserProfileResponse>("/api/users/me");

		return response.data;
	},

	updateProfile: async (request: UpdateProfileRequest) => {
		await axiosClient.put("/api/users/me", request);
	},

	changePassword: async (request: ChangePasswordRequest) => {
		await axiosClient.put("/api/users/me/password", request);
	},

	uploadAvatar: async (file: File) => {
		const formData = new FormData();

		formData.append("file", file);

		const response = await axiosClient.put<AvatarResponse>(
			"/api/users/me/avatar",
			formData,
			{
				headers: {
					"Content-Type": "multipart/form-data",
				},
			},
		);

		return response.data;
	},

	deleteAvatar: async () => {
		await axiosClient.delete("/api/users/me/avatar");
	},
};
