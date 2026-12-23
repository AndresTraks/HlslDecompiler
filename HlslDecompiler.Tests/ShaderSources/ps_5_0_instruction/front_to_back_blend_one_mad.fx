cbuffer C : register(b0)
{
	int steps;
	float threshold;
	float2 dir;
};

SamplerState s;
Texture2D t;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	int3 r1;
	float4 r2;
	r0 = float4(0, 0, 0, 0);
	r1.x = 0;
	while (true) {
		r1.y = (r1.x >= steps) ? -1 : 0;
		if (r1.y != 0) break;
		r1.y = asint((float)r1.x);
		r1.yz = asint(dir.xy * asfloat(r1.yy) + texcoord.xy);
		r2 = t.SampleLevel(s, asfloat(r1.yz), 0);
		r1.y = (r2.w < 0.00999999978) ? -1 : 0;
		if (r1.y != 0) {
			r1.y = r1.x + 1;
			r1.x = r1.y;
			continue;
		}
		r1.y = asint(-(r0.w) + 1);
		r2 = r2 * asfloat(r1.y) + r0;
		r1.y = (threshold < r2.w) ? -1 : 0;
		if (r1.y != 0) {
			r0 = r2;
			break;
		}
		r0 = r2;
		r1.x = r1.x + 1;
	}
	o = r0;

	return o;
}
