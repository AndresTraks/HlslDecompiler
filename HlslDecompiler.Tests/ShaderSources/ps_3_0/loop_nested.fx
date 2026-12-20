float count;
float count2;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float t0 = 3;
	float4 t1 = 0;
	float4 t2 = 0;
	for (int i = 0; i < 255; i++) {
		if (t0 >= count) {
			break;
		}
		float t3 = 5;
		for (int j = 0; j < 255; j++) {
			if (t3 >= count2) {
				break;
			}
			t1 += texcoord;
			t3++;
		}
		t0++;
		t2 += texcoord;
	}
	return t1 + t2;
}
