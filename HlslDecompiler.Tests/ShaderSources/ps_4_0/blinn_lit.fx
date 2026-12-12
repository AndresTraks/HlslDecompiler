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
	float3 t0 = normalize(normalize(i.texcoord) + lightDir);
	float3 t1 = normalize(i.normal);
	float t2 = dot(t1, lightDir);
	float t3 = dot(t1, t0);
	float2 t4 = lit(t2, t3, shininess).yz;
	return diffuseColor * t4.x + ambient + specularColor * t4.y;
}
