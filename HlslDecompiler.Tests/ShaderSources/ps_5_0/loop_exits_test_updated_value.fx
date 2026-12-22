cbuffer C : register(b0)
{
	int n;
	float k;
};

Texture1D<float> t;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	float t0 = sv_position.x;
	int t1 = 0;
	while (true) {
		t0 = 0.5 * t0 + t.Load(int2(t1, 0)).x;
		t1++;
		if (t0 < k) {
			break;
		}
		if (t1 >= n) {
			t0 = -1;
			break;
		}
	}
	return float4(t0, (float)t1, 0, 1);
}
