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
	return diffuseColor * lit(t2, t3, shininess).y + ambient + specularColor * lit(t2, t3, shininess).z;
}
