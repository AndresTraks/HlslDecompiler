float3 lightDir;
float3 eyeDir;
float shininess;

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : COLOR
{
	float3 t0 = normalize(i.texcoord);
	float3 t1 = cross(t0, i.texcoord1);
	float t2 = sign(dot(eyeDir, t0));
	float t3 = dot(lightDir, t0);
	float3 t4 = normalize(lightDir + eyeDir);
	float t5 = dot(t0, t4);
	float2 t6 = lit(t3, t5, shininess).yz;
	float t7 = t6.y * t6.y;
	return t2 * t7 + float4(1, t6.x * (dot(t1, t1) / length(t1)), t6.y, 1);
}
