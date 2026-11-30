using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using EblueWorkPlan.Models;

namespace EblueWorkPlan.Controllers
{
    public class CapacityFundsController : Controller
    {
        private readonly WorkplandbContext _context;

        public CapacityFundsController(WorkplandbContext context)
        {
            _context = context;
        }

        // GET: CapacityFunds
        public async Task<IActionResult> Index()
        {
              return View(await _context.CapacityFunds.ToListAsync());
        }

        // GET: CapacityFunds/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || _context.CapacityFunds == null)
            {
                return NotFound();
            }

            var capacityFunds = await _context.CapacityFunds
                .FirstOrDefaultAsync(m => m.CapacityFundId == id);
            if (capacityFunds == null)
            {
                return NotFound();
            }

            return View(capacityFunds);
        }

        // GET: CapacityFunds/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: CapacityFunds/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("CapacityFundId,capacityFundName")] CapacityFunds capacityFunds)
        {
            if (ModelState.IsValid)
            {
                _context.Add(capacityFunds);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(capacityFunds);
        }

        // GET: CapacityFunds/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null || _context.CapacityFunds == null)
            {
                return NotFound();
            }

            var capacityFunds = await _context.CapacityFunds.FindAsync(id);
            if (capacityFunds == null)
            {
                return NotFound();
            }
            return View(capacityFunds);
        }

        // POST: CapacityFunds/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("CapacityFundId,capacityFundName")] CapacityFunds capacityFunds)
        {
            if (id != capacityFunds.CapacityFundId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(capacityFunds);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CapacityFundsExists(capacityFunds.CapacityFundId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(capacityFunds);
        }

        // GET: CapacityFunds/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null || _context.CapacityFunds == null)
            {
                return NotFound();
            }

            var capacityFunds = await _context.CapacityFunds
                .FirstOrDefaultAsync(m => m.CapacityFundId == id);
            if (capacityFunds == null)
            {
                return NotFound();
            }

            return View(capacityFunds);
        }

        // POST: CapacityFunds/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (_context.CapacityFunds == null)
            {
                return Problem("Entity set 'WorkplandbContext.CapacityFunds'  is null.");
            }
            var capacityFunds = await _context.CapacityFunds.FindAsync(id);
            if (capacityFunds != null)
            {
                _context.CapacityFunds.Remove(capacityFunds);
            }
            
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool CapacityFundsExists(int id)
        {
          return _context.CapacityFunds.Any(e => e.CapacityFundId == id);
        }
    }
}
