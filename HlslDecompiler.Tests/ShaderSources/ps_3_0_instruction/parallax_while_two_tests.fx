float heightScale;
int steps;
sampler2D heightMap;
sampler2D colorMap;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	r0.x = dot(i.texcoord1.xyz, i.texcoord1.xyz);
	r0.x = rsqrt(r0.x);
	r0.xy = r0.xx * i.texcoord1.xy;
	r0.xy = r0.xy * heightScale.xx;
	r0.z = 1.0 / steps.x;
	r1 = float4(1, 1, 0, 0) * i.texcoord.xyxx;
	r1 = tex2Dlod(heightMap, r1);
	r2.zw = 0;
	r2.xy = i.texcoord.xy;
	r0.w = 1;
	r3.x = r1.x;
	r1.y = 0;
	[loop]
	for (int i0 = 0; i0 < 255; i0++) {
		r1.z = r1.y + -steps.x;
		r1.w = -r0.w + r3.x;
		r1.w = (r1.w >= 0) ? -0 : -1;
		r1.z = (r1.z >= 0) ? 0 : r1.w;
		r1.z = (r1.z >= 0) ? 1 : 0;
		if (r1.z != -r1.z) break;
		r0.w = -r0.z + r0.w;
		r2.xy = r0.xy * -r0.zz + r2.xy;
		r3 = tex2Dlod(heightMap, r2);
		r1.y = r1.y + 1;
	}
	o = tex2D(colorMap, r2.xy);

	return o;
}
