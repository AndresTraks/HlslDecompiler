float3 cameraPosition;
float ior;

SamplerState linearSampler;
TextureCube environment;

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	float3 normal : NORMAL;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	int4 r0;
	float4 r1;
	float3 r2;
	int4 r3;
	float4 r4;
	r0.x = asint(1 / ior);
	r0.y = asint(asfloat(r0.x) * asfloat(r0.x));
	r1.xyz = i.texcoord.xyz + -(cameraPosition.xyz);
	r0.z = asint(dot(r1.xyz, r1.xyz));
	r0.z = asint(rsqrt(asfloat(r0.z)));
	r1.xyz = asfloat(r0.zzz) * r1.xyz;
	r0.z = asint(dot(i.normal.xyz, i.normal.xyz));
	r0.z = asint(rsqrt(asfloat(r0.z)));
	r2 = asfloat(r0.zzz) * i.normal.xyz;
	r0.z = asint(dot(r1.xyz, r2.xyz));
	r0.w = asint(-(asfloat(r0.z)) * asfloat(r0.z) + 1);
	r0.y = asint(-(asfloat(r0.y)) * asfloat(r0.w) + 1);
	r0.w = asint(-(asfloat(r0.w)) * 0.5625 + 1);
	r1.w = sqrt(asfloat(r0.y));
	r0.y = (asfloat(r0.y) >= 0) ? -1 : 0;
	r1.w = asfloat(r0.x) * asfloat(r0.z) + r1.w;
	r3.xyz = asint(r2.xyz * r1.www);
	r3.xyz = asint(asfloat(r0.xxx) * r1.xyz + -(asfloat(r3.xyz)));
	r3.xyz = r0.yyy & r3.xyz;
	r3 = asint(environment.Sample(linearSampler, asfloat(r3.xyz)));
	r0.x = asint(sqrt(asfloat(r0.w)));
	r0.y = (asfloat(r0.w) >= 0) ? -1 : 0;
	r0.x = asint(asfloat(r0.z) * 0.75 + asfloat(r0.x));
	r0.z = asint(asfloat(r0.z) + asfloat(r0.z));
	r4.xyz = r2.xyz * -(asfloat(r0.zzz)) + r1.xyz;
	r4 = environment.Sample(linearSampler, r4.xyz);
	r0.xzw = asint(r2.xyz * asfloat(r0.xxx));
	r1.w = saturate(dot(-(r1.xyz), r2.xyz));
	r0.xzw = asint(r1.xyz * float3(0.75, 0.75, 0.75) + -(asfloat(r0.xzw)));
	r0.xyz = r0.xzw & r0.yyy;
	r0 = asint(environment.Sample(linearSampler, asfloat(r0.xyz)));
	r0.xyz = asint(asfloat(r0.xyz) * float3(0.5, 0.5, 0.5));
	r0.xyz = asint(asfloat(r3.xyz) * float3(0.5, 0.5, 0.5) + asfloat(r0.xyz));
	r0.w = asint(-(r1.w) + 1);
	r1.xyz = -(asfloat(r0.xyz)) + r4.xyz;
	r1.w = asfloat(r0.w) * asfloat(r0.w);
	r1.w = r1.w * r1.w;
	r0.w = asint(asfloat(r0.w) * r1.w);
	o.xyz = asfloat(r0.www) * r1.xyz + asfloat(r0.xyz);
	o.w = 1;

	return o;
}
