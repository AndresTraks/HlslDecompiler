struct Element
{
	min16int i;
	min16int j;
	min16uint u;
	min16uint v;
};

StructuredBuffer<Element> elements : register(t0);

min16float2 main(nointerpolation int index : INDEX) : SV_Target
{
	min16float2 o;

	int2 r0;
	int3 r1;
	r0 = uint2(elements[index].u, elements[index].v);
	r1.xy = int2(elements[index].i, elements[index].j);
	r0.x = r0.x + r1.x;
	r1.z = r1.y + r0.x;
	r0.x = r1.y + r1.x;
	o.y = (float)(uint)r0.x;
	r0.x = r0.y + r1.z;
	o.x = (float)r0.x;

	return o;
}
