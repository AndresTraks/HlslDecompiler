cbuffer Frame : register(b0)
{
	float3 cameraPos;
	uint count;
	float3 lp[4];
};

struct PS_IN
{
	float3 position : POSITION;
	float3 normal : NORMAL;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	int4 r2;
	int4 r3;
	float4 r4;
	r0.x = dot(i.normal.xyz, i.normal.xyz);
	r0.x = rsqrt(r0.x);
	r0.xyz = r0.xxx * i.normal.xyz;
	r1.xyz = -(i.position.xyz) + cameraPos.xyz;
	r0.w = dot(r1.xyz, r1.xyz);
	r0.w = rsqrt(r0.w);
	r2.xyz = asint(r0.www * r1.xyz);
	r1.w = saturate(dot(r0.xyz, asfloat(r2.xyz)));
	r3.xyz = int3(0, 0, 0);
	r2.w = 0;
	while (true) {
		r3.w = ((uint)r2.w >= count) ? -1 : 0;
		if (r3.w != 0) break;
		r4.xyz = -(i.position.xyz) + lp[r2.w].xyz;
		r3.w = asint(dot(r4.xyz, r4.xyz));
		r3.w = asint(sqrt(asfloat(r3.w)));
		r4.xyz = r4.xyz / asfloat(r3.www);
		r4.xyz = r1.xyz * r0.www + r4.xyz;
		r4.w = dot(r4.xyz, r4.xyz);
		r4.w = rsqrt(r4.w);
		r4.xyz = r4.www * r4.xyz;
		r4.w = saturate(dot(asfloat(r2.xyz), r4.xyz));
		r4.x = saturate(dot(r0.xyz, r4.xyz));
		r4.x = r4.x * r4.w;
		r4.x = r1.w * r4.x;
		r3.xyz = asint(r4.xxx * asfloat(r3.www) + asfloat(r3.xyz));
		r2.w = r2.w + 1;
	}
	o.xyz = asfloat(r3.xyz);
	o.w = 1;

	return o;
}
