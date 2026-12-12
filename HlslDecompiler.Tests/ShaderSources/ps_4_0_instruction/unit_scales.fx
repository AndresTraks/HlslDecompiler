float rotationDegrees;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float4 color : COLOR;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float3 r0;
	float r1;
	float2 r2;
	r0.x = i.color.w + 1;
	r0.x = log2(r0.x);
	r0.y = i.texcoord.x * rotationDegrees;
	r0.xz = r0.xy * float2(0.301030010, 0.0174532924);
	r0.y = -(r0.y) * 0.0174532924 + i.texcoord.y;
	r1 = sin(r0.z);
	r2.x = cos(r0.z);
	r2.y = r1.x;
	o.xy = r0.xx * r2.xy;
	r0.x = log2(i.color.x);
	r0.x = r0.x * i.color.y;
	o.zw = r0.yx * float2(57.2957802, 0.301030010);

	return o;
}
