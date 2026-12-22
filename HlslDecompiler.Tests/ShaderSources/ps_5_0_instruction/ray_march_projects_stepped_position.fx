cbuffer C : register(b0)
{
	float4x4 proj;
	float stepSize;
	uint maxSteps;
};

SamplerState s;
Texture2D depthTex;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 position : POSITION;
	float3 normal : NORMAL;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	int3 r1;
	float2 r2;
	r0.w = 1;
	r0.xyz = i.position.xyz;
	r1.x = 0;
	while (true) {
		r1.y = ((uint)r1.x >= maxSteps) ? -1 : 0;
		if (r1.y != 0) break;
		r0.xyz = i.normal.xyz * stepSize + r0.xyz;
		r2.x = dot(r0, transpose(proj)[0]);
		r2.y = dot(r0, transpose(proj)[1]);
		r1.y = asint(dot(r0, transpose(proj)[2]));
		r1.z = asint(dot(r0, transpose(proj)[3]));
		r2 = r2.xy / asfloat(r1.zz);
		r1.y = asint(asfloat(r1.y) / asfloat(r1.z));
		r1.z = asint(depthTex.SampleLevel(s, r2.xy, 0).x);
		r1.y = (asfloat(r1.z) < asfloat(r1.y)) ? -1 : 0;
		if (r1.y != 0) {
			o.xy = r2.xy;
			o.zw = float2(0, 1);
			return o;
		}
		r1.x = r1.x + 1;
	}
	o = float4(0, 0, 0, 0);

	return o;
}
