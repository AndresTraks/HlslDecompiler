cbuffer C : register(b0)
{
	int count;
};

SamplerState s;
Texture2D t;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 x0[8];

	x0[0].x = t.SampleLevel(s, texcoord, 0).x;
	float2 t0 = texcoord.yx + float2(0, 0.0199999996);
	x0[1].x = t.SampleLevel(s, float2(texcoord.x + 0.00999999978, t0.x), 0).x;
	x0[2].x = t.SampleLevel(s, t0.yx, 0).x;
	float2 t1 = texcoord.yx + float2(0, 0.0399999991);
	x0[3].x = t.SampleLevel(s, float2(texcoord.x + 0.0299999993, t1.x), 0).x;
	x0[4].x = t.SampleLevel(s, t1.yx, 0).x;
	float2 t2 = texcoord.yx + float2(0, 0.0599999987);
	x0[5].x = t.SampleLevel(s, float2(texcoord.x + 0.0499999970, t2.x), 0).x;
	x0[6].x = t.SampleLevel(s, t2.yx, 0).x;
	x0[7].x = t.SampleLevel(s, texcoord + float2(0.0700000003, 0), 0).x;
	int t3 = 1;
	while (t3 < 8) {
		int t4 = t3 - 1;
		float t5 = x0[t3].x;
		t3++;
		while (true) {
			float t6 = x0[t4].x;
			bool t7 = t4 >= 0 && t5 < t6;
			if (!t7) {
				break;
			}
			int t8 = t4 + 1;
			t4--;
			x0[t8].x = t6;
		}
		x0[t4 + 1].x = t5;
	}
	return float4(x0[3].x, x0[4].x, x0[count & 7].x, 0.5 * (x0[0].x + x0[7].x));
}
