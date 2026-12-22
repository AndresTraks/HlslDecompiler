float3 lightDir;
float4 specCol;
float power;
sampler2D diffuse;
sampler2D normalMap;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	half3 texcoord1 : TEXCOORD1;
};

half4 main(PS_IN i) : COLOR
{
	half4 o;

	float4 r0;
	half4 r1;
	r0.x = half(dot(i.texcoord1.xyz, i.texcoord1.xyz));
	r0.x = half(rsqrt(r0.x));
	r0.xyz = i.texcoord1.xyz * r0.xxx + lightDir.xyz;
	r1.xyz = normalize(r0.xyz);
	r0 = tex2D(normalMap, i.texcoord.xy);
	r0.xyz = half3(r0.xyz * 2 + -1);
	r0.w = saturate(dot(r0.xyz, r1.xyz));
	r0.x = half(saturate(dot(r0.xyz, lightDir.xyz)));
	r1.x = pow(r0.w, power.x);
	r0.yzw = r1.xxx * specCol.xyz;
	r1 = tex2D(diffuse, i.texcoord.xy);
	o.xyz = r1.xyz * r0.xxx + r0.yzw;
	o.w = r1.w;

	return o;
}
