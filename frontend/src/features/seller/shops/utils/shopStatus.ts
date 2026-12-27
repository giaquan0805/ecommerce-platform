export const getShopStatus = (status?: string) => {
	switch (status) {
		case "Pending":
			return {
				label: "Chờ duyệt",
				color: "warning",
			};

		case "Active":
			return {
				label: "Đang hoạt động",
				color: "success",
			};

		case "Rejected":
			return {
				label: "Bị từ chối",
				color: "danger",
			};

		case "Suspended":
			return {
				label: "Đình chỉ",
				color: "secondary",
			};

		default:
			return {
				label: status ?? "Không xác định",
				color: "secondary",
			};
	}
};
