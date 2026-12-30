cbuffer cb : register(b0)
{
	float depthScale;
	int steps;
};

SamplerState samp;
Texture2D heightMap;
Texture2D albedo;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	int3 r2;
	r0.xy = i.texcoord1.xy / i.texcoord1.zz;
	r0.xy = r0.xy * depthScale;
	r0.z = (float)steps;
	r0.xy = r0.xy / r0.zz;
	r0.z = 1 / r0.z;
	r0.w = heightMap.SampleLevel(samp, i.texcoord.xy, 0).x;
	r0.w = -(r0.w) + 1;
	r1.x = 0;
	r1.y = r0.w;
	r1.zw = i.texcoord.xy;
	while (true) {
		r2.x = (r1.x >= r1.y) ? -1 : 0;
		if (r2.x != 0) break;
		r2.xy = asint(-(r0.xy) + r1.zw);
		r2.z = asint(heightMap.SampleLevel(samp, asfloat(r2.xy), 0).x);
		r1.y = -(asfloat(r2.z)) + 1;
		r1.x = r0.z + r1.x;
		r2.z = (r1.x >= 1) ? -1 : 0;
		if (r2.z != 0) {
			r1.zw = asfloat(r2.xy);
			break;
		}
		r1.zw = asfloat(r2.xy);
	}
	o = albedo.Sample(samp, r1.zw);

	return o;
}
