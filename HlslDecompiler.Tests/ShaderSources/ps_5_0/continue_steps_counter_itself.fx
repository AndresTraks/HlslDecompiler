cbuffer C : register(b0)
{
	int n;
	float k;
};

Texture1D<float> t;

float4 main(float4 sv_position : SV_Position) : SV_Target
{
	float t0 = 0;
	float t1 = 0;
	for (int i = 0; i < n; i++) {
		float t3 = t.Load(int2(i, 0));
		if (t3 < k) {
			t0++;
			continue;
		}
		t1 += t3;
		if (t1 > 10) {
			t1 = 10;
			break;
		}
	}
	return float4(t1, t0, 0, 1);
}
