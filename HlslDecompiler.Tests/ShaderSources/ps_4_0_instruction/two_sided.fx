float3 lightDirection;
float3 viewPosition;

struct PS_IN
{
	float3 normal : NORMAL;
	float3 texcoord : TEXCOORD;
	float3 color : COLOR;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	int4 r0;
	float3 r1;
	r0.x = asint(dot(i.normal.xyz, i.normal.xyz));
	r0.x = asint(rsqrt(asfloat(r0.x)));
	r0.xyz = asint(asfloat(r0.xxx) * i.normal.xyz);
	r1 = -(i.texcoord.xyz) + viewPosition.xyz;
	r0.w = asint(dot(-(r1.xyz), i.normal.xyz));
	r0.w = (asfloat(r0.w) >= 0) ? -1 : 0;
	r0.xyz = (r0.www != 0) ? asint(-(asfloat(r0.xyz))) : r0.xyz;
	r0.x = asint(saturate(dot(asfloat(r0.xyz), -(lightDirection.xyz))));
	o.xyz = asfloat(r0.xxx) * i.color.xyz;
	o.w = 1;

	return o;
}
