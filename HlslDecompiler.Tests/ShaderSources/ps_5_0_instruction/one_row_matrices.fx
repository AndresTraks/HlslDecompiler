row_major float1x2 b;
float1x3 a;

float4 main(float4 v : V) : SV_Target
{
	float4 o;

	float2 r0;
	r0 = v.yy * b[0].xy;
	o.w = dot(r0.xy, v.zw);
	o.x = v.x * transpose(a)[0].x;
	o.y = v.x * transpose(a)[1].x;
	o.z = v.x * transpose(a)[2].x;

	return o;
}
