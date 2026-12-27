import { useState, useEffect } from "react";
import { getTryOnImage } from "../api/tryOnApi";

type TryOnResultImageProps = {
	id: number | string;
};

export const TryOnResultImage = ({ id }: TryOnResultImageProps) => {
	const [imageUrl, setImageUrl] = useState("");
	const [isError, setIsError] = useState(false);

	useEffect(() => {
		let disposed = false;
		let objectUrl = "";

		const loadImage = async () => {
			try {
				const blob = await getTryOnImage(id);

				if (disposed) {
					return;
				}

				objectUrl = URL.createObjectURL(blob);
				setImageUrl(objectUrl);
			} catch {
				if (!disposed) {
					setIsError(true);
				}
			}
		};

		void loadImage();

		return () => {
			disposed = true;

			if (objectUrl) {
				URL.revokeObjectURL(objectUrl);
			}
		};
	}, [id]);

	if (isError) {
		return <p>Không thể tải ảnh kết quả.</p>;
	}

	if (!imageUrl) {
		return <p>Đang tải ảnh kết quả...</p>;
	}

	return (
		<img
			src={imageUrl}
			alt="Kết quả AI thử đồ"
			className="try-on-result-image"
		/>
	);
};
