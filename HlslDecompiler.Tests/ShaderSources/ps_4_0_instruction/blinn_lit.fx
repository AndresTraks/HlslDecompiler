float4 ambient;
float4 diffuseColor;
float4 specularColor;
float shininess;
float3 lightDir;

struct PS_IN
{
	float3 normal : NORMAL;
	float3 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	int4 r0;
	float4 r1;
	r0.x = asint(dot(i.texcoord.xyz, i.texcoord.xyz));
	r0.x = asint(rsqrt(asfloat(r0.x)));
	r0.xyz = asint(i.texcoord.xyz * asfloat(r0.xxx) + lightDir.xyz);
	r0.w = asint(dot(asfloat(r0.xyz), asfloat(r0.xyz)));
	r0.w = asint(rsqrt(asfloat(r0.w)));
	r0.xyz = asint(asfloat(r0.www) * asfloat(r0.xyz));
	r0.w = asint(dot(i.normal.xyz, i.normal.xyz));
	r0.w = asint(rsqrt(asfloat(r0.w)));
	r1.xyz = asfloat(r0.www) * i.normal.xyz;
	r0.x = asint(dot(r1.xyz, asfloat(r0.xyz)));
	r0.y = asint(dot(r1.xyz, lightDir));
	r0.zw = (asfloat(r0.xy) >= float2(0, 0)) ? -1 : 0;
	r0.x = asint(log2(asfloat(r0.x)));
	r0.x = asint(asfloat(r0.x) * shininess);
	r0.x = asint(exp2(asfloat(r0.x)));
	r0.y = asint(max(asfloat(r0.y), 0));
	r1 = diffuseColor * asfloat(r0.y) + ambient;
	r0.y = r0.w & r0.z;
	r0.x = r0.x & r0.y;
	o = specularColor * asfloat(r0.x) + r1;

	return o;
}
