float2 texel;
int taps;
sampler2D tex;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float3 r2;
	float4 r3;
	r0.zw = 0;
	r1 = 0;
	r2.x = 0;
	r2.y = -taps.x;
	[loop]
	for (int i0 = 0; i0 < 255; i0++) {
		if (taps.x < r2.y) break;
		r2.z = r2.y * -r2.y;
		r2.z = r2.z * 0.14426951;
		r2.z = exp2(r2.z);
		r0.xy = r2.yy * texel.xy + texcoord.xy;
		r3 = tex2Dlod(tex, r0);
		r1 = r3 * r2.z + r1;
		r2.x = r2.z + r2.x;
		r2.y = r2.y + 1;
	}
	r0.x = 1 / r2.x;
	o = r0.x * r1;

	return o;
}
