float4 tint;

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	float4 color : COLOR;
	float2 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	int4 r0;
	float3 r1;
	r0.xyz = asint(max(i.texcoord.xyz, float3(0, 0, 0)));
	r0.w = asint(dot(asfloat(r0.xyz), asfloat(r0.xyz)));
	r0.w = (asfloat(r0.w) != 0) ? -1 : 0;
	r1 = i.color.xyz * tint.xyz;
	r0.xyz = asint(asfloat(r0.xyz) * r1.xyz);
	r0.xyz = (r0.www != 0) ? r0.xyz : asint(r1.xyz);
	r1.xy = max(i.texcoord1.xy, float2(0, 0));
	r0.w = asint(dot(r1.xy, r1.xy));
	r0.w = (asfloat(r0.w) != 0) ? -1 : 0;
	r0.w = (r0.w != 0) ? 1065353216 : 1056964608;
	o.xyz = asfloat(r0.www) * asfloat(r0.xyz);
	r0.xyz = asint(saturate(i.color.xyz));
	r0.x = asint(asfloat(r0.y) * asfloat(r0.x));
	r0.x = asint(asfloat(r0.z) * asfloat(r0.x));
	r0.x = (asfloat(r0.x) != 0) ? -1 : 0;
	o.w = asfloat(r0.x & asint(i.color.w));

	return o;
}
