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
	float t4 = dot(t0, normalize(lightDir + eyeDir));
	float2 t5 = lit(t3, t4, shininess).yz;
	float t6 = t5.y * t5.y;
	return t2 * t6 + float4(1, t5.x * (dot(t1, t1) / length(t1)), t5.y, 1);
}
