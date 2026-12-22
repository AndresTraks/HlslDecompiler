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
	for (int t2 = 0; t2 < n; t2++) {
		for (int t3 = 0; t3 < m; t3++) {
			float t4 = t.Load(int2(t2 * m + t3, 0)).x;
			if (k < t4) {
				t0 = int2(t2, t3);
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
