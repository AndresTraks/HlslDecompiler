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
	half3 t0 = 2 * tex2D(normalMap, i.texcoord).xyz - 1;
	half t1 = saturate(dot(lightDir, t0));
	half4 t2 = tex2D(diffuse, i.texcoord);
	half3 t3 = normalize(normalize(i.texcoord1) + lightDir);
	half t4 = pow(saturate(dot(t0, t3)), power);
	return float4(t1 * t2.xyz + t4 * specCol.xyz, t2.w);
}
