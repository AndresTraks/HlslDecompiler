cbuffer C : register(b0)
{
	int n;
	int m;
	float k;
};

Texture1D<float> t;

float4 main(float4 sv_position : SV_Position) : SV_Target
{
	int2 t0 = -1;
	float t1 = 0;
	for (int i = 0; i < n; i++) {
		for (int j = 0; j < m; j++) {
			float t4 = t.Load(int2(i * m + j, 0));
			if (k < t4) {
				t0 = int2(i, j);
				t1 = t4;
				break;
			}
		}
		if (t0.x >= 0) {
			break;
		}
	}
	return float4(t1, (float2)t0, 1);
}
